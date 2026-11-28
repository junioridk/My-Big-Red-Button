
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.IO;

namespace My_Big_Red_Button
{
    public partial class Form1 : Form
    {
        [DllImport("winmm.dll")]
        private static extern long mciSendString(
            string command,
            System.Text.StringBuilder? returnValue,
            int returnLength,
            IntPtr winHandle
        );

        private readonly Random random = new Random();
        private readonly List<Block> blocks = new List<Block>();

        private Image dirtImage;
        private readonly string soundPath;
        private System.Windows.Forms.Timer physicsTimer;
        private readonly Stopwatch stopwatch = new Stopwatch();

        private const int BLOCK_SIZE = 128;
        private const int GRID_SIZE = BLOCK_SIZE;

        private const float GRAVITY = 2200f;
        private const float MAX_VELOCITY = 1800f;
        private const float BOUNCE = 0.38f;
        private const float AIR_RESISTANCE = 0.999f;
        private const float GROUND_FRICTION = 0.88f;

        private const float POSITION_CORRECTION = 0.8f;

        private Block? draggedBlock;
        private Point dragOffset;
        private Point lastMousePosition;
        private long lastDragTime;

        private readonly Dictionary<(int, int), List<int>> spatialGrid =
            new Dictionary<(int, int), List<int>>();

        private readonly HashSet<long> checkedPairs =
            new HashSet<long>();

        public Form1()
        {
            InitializeComponent();

            string baseDirectory = AppDomain.CurrentDomain.BaseDirectory;

            string imagePath = Path.Combine(
                baseDirectory,
                "11635.jpg"
            );

            soundPath = Path.Combine(
                baseDirectory,
                "button-click.mp3"
            );

            dirtImage = Image.FromFile(imagePath);

            SetStyle(
                ControlStyles.UserPaint |
                ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw,
                true
            );

            UpdateStyles();

            physicsTimer = new System.Windows.Forms.Timer();
            physicsTimer.Interval = 16;
            physicsTimer.Tick += PhysicsTimer_Tick;

            stopwatch.Start();
            physicsTimer.Start();
        }

        private void Form1_Load(object sender, EventArgs e)
        {
        }

        private void circular_Button1_Click(object sender, EventArgs e)
        {
            mciSendString("close myClick", null, 0, IntPtr.Zero);

            mciSendString(
                $"open \"{soundPath}\" type mpegvideo alias myClick",
                null,
                0,
                IntPtr.Zero
            );

            mciSendString("play myClick", null, 0, IntPtr.Zero);

            int maxX = Math.Max(0, ClientSize.Width - BLOCK_SIZE);

            Block block = new Block(
                random.Next(maxX + 1),
                0
            );

            blocks.Add(block);

            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);

            Graphics g = e.Graphics;

            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.SmoothingMode = SmoothingMode.None;

            foreach (Block block in blocks)
            {
                RectangleF bounds = new RectangleF(
                    block.X,
                    block.Y,
                    BLOCK_SIZE,
                    BLOCK_SIZE
                );

                g.DrawImage(
                    dirtImage,
                    bounds,
                    new Rectangle(0, 0, dirtImage.Width, dirtImage.Height),
                    GraphicsUnit.Pixel
                );
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);

            if (e.Button != MouseButtons.Left)
                return;

            for (int i = blocks.Count - 1; i >= 0; i--)
            {
                Block block = blocks[i];

                RectangleF bounds = new RectangleF(
                    block.X,
                    block.Y,
                    BLOCK_SIZE,
                    BLOCK_SIZE
                );

                if (!bounds.Contains(e.Location))
                    continue;

                draggedBlock = block;

                dragOffset = new Point(
                    (int)(e.X - block.X),
                    (int)(e.Y - block.Y)
                );

                lastMousePosition = e.Location;
                lastDragTime = stopwatch.ElapsedMilliseconds;

                block.VelocityX = 0;
                block.VelocityY = 0;

                blocks.RemoveAt(i);
                blocks.Add(block);

                Capture = true;

                Invalidate();
                break;
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);

            if (draggedBlock == null)
                return;

            Block block = draggedBlock;

            long currentTime = stopwatch.ElapsedMilliseconds;
            float elapsed = (currentTime - lastDragTime) / 1000f;

            if (elapsed > 0.001f)
            {
                block.VelocityX =
                    (e.X - lastMousePosition.X) / elapsed;

                block.VelocityY =
                    (e.Y - lastMousePosition.Y) / elapsed;

                block.VelocityX = Math.Clamp(
                    block.VelocityX,
                    -MAX_VELOCITY,
                    MAX_VELOCITY
                );

                block.VelocityY = Math.Clamp(
                    block.VelocityY,
                    -MAX_VELOCITY,
                    MAX_VELOCITY
                );
            }

            lastMousePosition = e.Location;
            lastDragTime = currentTime;

            block.X = Math.Clamp(
                e.X - dragOffset.X,
                0,
                Math.Max(0, ClientSize.Width - BLOCK_SIZE)
            );

            block.Y = Math.Clamp(
                e.Y - dragOffset.Y,
                0,
                Math.Max(0, ClientSize.Height - BLOCK_SIZE)
            );

            Invalidate();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);

            if (e.Button == MouseButtons.Left)
            {
                draggedBlock = null;
                Capture = false;
            }
        }

        private void PhysicsTimer_Tick(object? sender, EventArgs e)
        {
            float dt = (float)stopwatch.Elapsed.TotalSeconds;
            stopwatch.Restart();

            dt = Math.Clamp(dt, 0.001f, 0.033f);

            foreach (Block block in blocks)
            {
                if (block == draggedBlock)
                    continue;

                block.VelocityY += GRAVITY * dt;

                block.VelocityX *= AIR_RESISTANCE;

                block.VelocityX = Math.Clamp(
                    block.VelocityX,
                    -MAX_VELOCITY,
                    MAX_VELOCITY
                );

                block.VelocityY = Math.Clamp(
                    block.VelocityY,
                    -MAX_VELOCITY,
                    MAX_VELOCITY
                );

                block.X += block.VelocityX * dt;
                block.Y += block.VelocityY * dt;
            }

            for (int i = 0; i < 2; i++)
            {
                HandleWallCollisions();
                HandleBlockCollisions();
            }

            foreach (Block block in blocks)
            {
                if (block == draggedBlock)
                    continue;

                if (block.Y + BLOCK_SIZE >= ClientSize.Height - 1)
                {
                    block.VelocityX *= GROUND_FRICTION;

                    if (Math.Abs(block.VelocityY) < 12f)
                        block.VelocityY = 0;

                    if (Math.Abs(block.VelocityX) < 5f)
                        block.VelocityX = 0;
                }
            }

            Invalidate();
        }

        private void HandleWallCollisions()
        {
            foreach (Block block in blocks)
            {
                if (block == draggedBlock)
                    continue;

                if (block.X < 0)
                {
                    block.X = 0;
                    block.VelocityX =
                        Math.Abs(block.VelocityX) * BOUNCE;
                }

                if (block.X + BLOCK_SIZE > ClientSize.Width)
                {
                    block.X = Math.Max(
                        0,
                        ClientSize.Width - BLOCK_SIZE
                    );

                    block.VelocityX =
                        -Math.Abs(block.VelocityX) * BOUNCE;
                }

                if (block.Y < 0)
                {
                    block.Y = 0;
                    block.VelocityY =
                        Math.Abs(block.VelocityY) * BOUNCE;
                }

                if (block.Y + BLOCK_SIZE > ClientSize.Height)
                {
                    block.Y = Math.Max(
                        0,
                        ClientSize.Height - BLOCK_SIZE
                    );

                    block.VelocityY =
                        -Math.Abs(block.VelocityY) * BOUNCE;

                    if (Math.Abs(block.VelocityY) < 12f)
                        block.VelocityY = 0;
                }
            }
        }

        private void BuildSpatialGrid()
        {
            spatialGrid.Clear();

            for (int i = 0; i < blocks.Count; i++)
            {
                Block block = blocks[i];

                int left = (int)Math.Floor(block.X / GRID_SIZE);
                int right = (int)Math.Floor(
                    (block.X + BLOCK_SIZE - 0.01f) / GRID_SIZE
                );

                int top = (int)Math.Floor(block.Y / GRID_SIZE);
                int bottom = (int)Math.Floor(
                    (block.Y + BLOCK_SIZE - 0.01f) / GRID_SIZE
                );

                for (int x = left; x <= right; x++)
                {
                    for (int y = top; y <= bottom; y++)
                    {
                        var key = (x, y);

                        if (!spatialGrid.TryGetValue(key, out var cell))
                        {
                            cell = new List<int>();
                            spatialGrid.Add(key, cell);
                        }

                        cell.Add(i);
                    }
                }
            }
        }

        private void HandleBlockCollisions()
        {
            BuildSpatialGrid();
            checkedPairs.Clear();

            foreach (var cell in spatialGrid.Values)
            {
                for (int i = 0; i < cell.Count; i++)
                {
                    for (int j = i + 1; j < cell.Count; j++)
                    {
                        int indexA = cell[i];
                        int indexB = cell[j];

                        int first = Math.Min(indexA, indexB);
                        int second = Math.Max(indexA, indexB);

                        long pairKey =
                            ((long)first << 32) | (uint)second;

                        if (!checkedPairs.Add(pairKey))
                            continue;

                        ResolveCollision(
                            blocks[first],
                            blocks[second]
                        );
                    }
                }
            }
        }

        private void ResolveCollision(Block a, Block b)
        {
            float overlapX =
                Math.Min(a.X + BLOCK_SIZE, b.X + BLOCK_SIZE)
                - Math.Max(a.X, b.X);

            float overlapY =
                Math.Min(a.Y + BLOCK_SIZE, b.Y + BLOCK_SIZE)
                - Math.Max(a.Y, b.Y);

            if (overlapX <= 0 || overlapY <= 0)
                return;

            bool horizontal = overlapX < overlapY;

            float nx = 0;
            float ny = 0;
            float overlap;

            if (horizontal)
            {
                nx = a.X + BLOCK_SIZE / 2f <
                     b.X + BLOCK_SIZE / 2f ? 1 : -1;

                overlap = overlapX;
            }
            else
            {
                ny = a.Y + BLOCK_SIZE / 2f <
                     b.Y + BLOCK_SIZE / 2f ? 1 : -1;

                overlap = overlapY;
            }

            float invMassA = a == draggedBlock ? 0 : 1;
            float invMassB = b == draggedBlock ? 0 : 1;

            float totalInvMass = invMassA + invMassB;

            if (totalInvMass == 0)
                return;

            float correction =
                Math.Max(overlap - 0.01f, 0) *
                POSITION_CORRECTION / totalInvMass;

            a.X -= nx * correction * invMassA;
            a.Y -= ny * correction * invMassA;

            b.X += nx * correction * invMassB;
            b.Y += ny * correction * invMassB;

            float relativeVelocity =
                (b.VelocityX - a.VelocityX) * nx +
                (b.VelocityY - a.VelocityY) * ny;

            if (relativeVelocity >= 0)
                return;

            float impulse =
                -(1f + BOUNCE) * relativeVelocity / totalInvMass;

            a.VelocityX -= impulse * nx * invMassA;
            a.VelocityY -= impulse * ny * invMassA;

            b.VelocityX += impulse * nx * invMassB;
            b.VelocityY += impulse * ny * invMassB;
        }

        private class Block
        {
            public float X;
            public float Y;

            public float VelocityX;
            public float VelocityY;

            public Block(float x, float y)
            {
                X = x;
                Y = y;

                VelocityX = 0;
                VelocityY = 0;
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            physicsTimer.Stop();
            physicsTimer.Dispose();

            mciSendString("close myClick", null, 0, IntPtr.Zero);

            dirtImage.Dispose();

            base.OnFormClosing(e);
        }
    }
}
