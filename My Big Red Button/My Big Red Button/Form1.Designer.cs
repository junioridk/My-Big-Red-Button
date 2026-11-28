namespace My_Big_Red_Button
{
    partial class Form1
    {
        /// <summary>
        ///  Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        ///  Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        ///  Required method for Designer support - do not modify
        ///  the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            circular_Button1 = new Circular_Button();
            SuspendLayout();
            // 
            // circular_Button1
            // 
            circular_Button1.BackColor = Color.Red;
            circular_Button1.FlatAppearance.BorderSize = 0;
            circular_Button1.FlatStyle = FlatStyle.Flat;
            circular_Button1.ForeColor = Color.White;
            circular_Button1.Location = new Point(921, 428);
            circular_Button1.Name = "circular_Button1";
            circular_Button1.Size = new Size(461, 464);
            circular_Button1.TabIndex = 0;
            circular_Button1.UseVisualStyleBackColor = false;
            circular_Button1.Click += circular_Button1_Click;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(17F, 41F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(2317, 1353);
            Controls.Add(circular_Button1);
            Name = "Form1";
            Text = "Form1";
            Load += Form1_Load;
            ResumeLayout(false);
        }

        #endregion

        private Circular_Button circular_Button1;
    }
}
