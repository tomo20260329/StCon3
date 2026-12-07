namespace StudyControl3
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
            button1 = new Button();
            clockPanel = new Panel();
            label1 = new Label();
            label2 = new Label();
            countdownPanel = new Panel();
            label3 = new Label();
            label4 = new Label();
            clockPanel.SuspendLayout();
            countdownPanel.SuspendLayout();
            SuspendLayout();
            // 
            // button1
            // 
            button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            button1.Location = new Point(749, 12);
            button1.Name = "button1";
            button1.Size = new Size(39, 40);
            button1.TabIndex = 0;
            button1.Text = "設定";
            button1.UseVisualStyleBackColor = true;
            button1.Click += button1_Click;
            // 
            // label1
            // 
            label1.Font = new Font("BIZ UDゴシック", 26F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label1.BackColor = Color.Transparent;
            label1.Location = new Point(0, 0);
            label1.Name = "label1";
            label1.Size = new Size(800, 52);
            label1.TabIndex = 1;
            label1.Text = "取得中";
            label1.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label2
            // 
            label2.Font = new Font("BIZ UDゴシック", 10F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label2.BackColor = Color.Transparent;
            label2.Location = new Point(0, 52);
            label2.Name = "label2";
            label2.Size = new Size(800, 28);
            label2.TabIndex = 2;
            label2.Text = "取得中";
            label2.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label3
            // 
            label3.Font = new Font("BIZ UDゴシック", 24F, FontStyle.Bold, GraphicsUnit.Point, 0);
            label3.BackColor = Color.Transparent;
            label3.Location = new Point(0, 0);
            label3.Name = "label3";
            label3.Size = new Size(800, 54);
            label3.TabIndex = 3;
            label3.Text = "00:00";
            label3.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // label4
            // 
            label4.Font = new Font("BIZ UDゴシック", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            label4.BackColor = Color.Transparent;
            label4.Location = new Point(0, 54);
            label4.Name = "label4";
            label4.Size = new Size(800, 32);
            label4.TabIndex = 4;
            label4.Text = "現在の状況";
            label4.TextAlign = ContentAlignment.MiddleCenter;
            // 
            // clockPanel
            // 
            clockPanel.BackColor = Color.White;
            clockPanel.Controls.Add(label1);
            clockPanel.Controls.Add(label2);
            clockPanel.Location = new Point(0, 8);
            clockPanel.Name = "clockPanel";
            clockPanel.Size = new Size(800, 80);
            clockPanel.TabIndex = 5;
            // 
            // countdownPanel
            // 
            countdownPanel.BackColor = Color.White;
            countdownPanel.Controls.Add(label3);
            countdownPanel.Controls.Add(label4);
            countdownPanel.Location = new Point(0, 330);
            countdownPanel.Name = "countdownPanel";
            countdownPanel.Size = new Size(800, 86);
            countdownPanel.TabIndex = 6;
            // 
            // Form1
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            Font = new Font("BIZ UDゴシック", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
            ClientSize = new Size(800, 450);
            Controls.Add(clockPanel);
            Controls.Add(countdownPanel);
            Controls.Add(button1);
            Name = "Form1";
            Text = "StudyControl3";
            clockPanel.ResumeLayout(false);
            countdownPanel.ResumeLayout(false);
            ResumeLayout(false);
        }

        #endregion

        private Button button1;
        private Panel clockPanel;
        private Panel countdownPanel;
        private Label label1;
        private Label label2;
        private Label label3;
        private Label label4;
    }
}
