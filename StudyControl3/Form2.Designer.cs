namespace StudyControl3
{
    partial class Form2
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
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
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            label1 = new Label();
            dateTimePicker1 = new DateTimePicker();
            label3 = new Label();
            button1 = new Button();
            button2 = new Button();
            checkBox1 = new CheckBox();
            checkBox2 = new CheckBox();
            checkBox3 = new CheckBox();
            checkBox4 = new CheckBox();
            checkBox5 = new CheckBox();
            label4 = new Label();
            designGroupBox = new GroupBox();
            backgroundCategoryComboBox = new ComboBox();
            backgroundPresetComboBox = new ComboBox();
            backgroundImageTextBox = new TextBox();
            backgroundImageButton = new Button();
            okButton = new Button();
            propertiesGroupBox = new GroupBox();
            propertiesButton = new Button();
            bgmGroupBox = new GroupBox();
            bgmCheckBox = new CheckBox();
            workBgmLabel = new Label();
            workBgmComboBox = new ComboBox();
            workBgmPathTextBox = new TextBox();
            workBgmButton = new Button();
            breakBgmLabel = new Label();
            breakBgmComboBox = new ComboBox();
            breakBgmPathTextBox = new TextBox();
            breakBgmButton = new Button();
            ambientSoundGroupBox = new GroupBox();
            ambientSoundCheckBox = new CheckBox();
            ambientSoundComboBox = new ComboBox();
            ambientSoundPathTextBox = new TextBox();
            ambientSoundButton = new Button();
            ambientSoundVolumeTrackBar = new TrackBar();
            ambientSoundVolumeLabel = new Label();
            soundGroupBox = new GroupBox();
            completionSoundComboBox = new ComboBox();
            dateTimePicker2 = new DateTimePicker();
            groupBox1 = new GroupBox();
            designGroupBox.SuspendLayout();
            bgmGroupBox.SuspendLayout();
            ambientSoundGroupBox.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)ambientSoundVolumeTrackBar).BeginInit();
            soundGroupBox.SuspendLayout();
            SuspendLayout();
            // 
            // label1
            // 
            label1.AutoSize = true;
            label1.Location = new Point(31, 20);
            label1.Name = "label1";
            label1.Size = new Size(0, 15);
            label1.TabIndex = 0;
            // 
            // dateTimePicker1
            // 
            dateTimePicker1.Checked = false;
            dateTimePicker1.CustomFormat = "HH:mm:ss";
            dateTimePicker1.Format = DateTimePickerFormat.Custom;
            dateTimePicker1.Location = new Point(27, 27);
            dateTimePicker1.Name = "dateTimePicker1";
            dateTimePicker1.ShowUpDown = true;
            dateTimePicker1.Size = new Size(72, 23);
            dateTimePicker1.TabIndex = 2;
            // 
            // label3
            // 
            label3.AutoSize = true;
            label3.Location = new Point(27, 66);
            label3.Name = "label3";
            label3.Size = new Size(31, 15);
            label3.TabIndex = 3;
            label3.Text = "詳細";
            // 
            // button1
            // 
            button1.Location = new Point(105, 27);
            button1.Name = "button1";
            button1.Size = new Size(64, 23);
            button1.TabIndex = 4;
            button1.Text = "スタート";
            button1.UseVisualStyleBackColor = true;
            button1.Click += startButton_Click;
            // 
            // button2
            // 
            button2.Location = new Point(175, 27);
            button2.Name = "button2";
            button2.Size = new Size(64, 23);
            button2.TabIndex = 5;
            button2.Text = "リセット";
            button2.UseVisualStyleBackColor = true;
            button2.Click += resetButton_Click;
            // 
            // checkBox1
            // 
            checkBox1.AutoSize = true;
            checkBox1.Location = new Point(27, 109);
            checkBox1.Name = "checkBox1";
            checkBox1.Size = new Size(111, 19);
            checkBox1.TabIndex = 6;
            checkBox1.Text = "タイマーの繰り返し";
            checkBox1.UseVisualStyleBackColor = true;
            // 
            // checkBox2
            // 
            checkBox2.AutoSize = true;
            checkBox2.Location = new Point(27, 134);
            checkBox2.Name = "checkBox2";
            checkBox2.Size = new Size(74, 19);
            checkBox2.TabIndex = 7;
            checkBox2.Text = "休憩時間";
            checkBox2.UseVisualStyleBackColor = true;
            // 
            // checkBox3
            // 
            checkBox3.AutoSize = true;
            checkBox3.Checked = true;
            checkBox3.CheckState = CheckState.Checked;
            checkBox3.Location = new Point(27, 84);
            checkBox3.Name = "checkBox3";
            checkBox3.Size = new Size(107, 19);
            checkBox3.TabIndex = 9;
            checkBox3.Text = "タイマーの有効化";
            checkBox3.UseVisualStyleBackColor = true;
            checkBox3.CheckedChanged += timerDisplayCheckBox_CheckedChanged;
            // 
            // checkBox4
            // 
            checkBox4.AutoSize = true;
            checkBox4.Location = new Point(155, 84);
            checkBox4.Name = "checkBox4";
            checkBox4.Size = new Size(131, 19);
            checkBox4.TabIndex = 10;
            checkBox4.Text = "作業完了音を有効化";
            checkBox4.UseVisualStyleBackColor = true;
            // 
            // checkBox5
            // 
            checkBox5.AutoSize = true;
            checkBox5.Location = new Point(155, 109);
            checkBox5.Name = "checkBox5";
            checkBox5.Size = new Size(131, 19);
            checkBox5.TabIndex = 11;
            checkBox5.Text = "休憩終了音を有効化";
            checkBox5.UseVisualStyleBackColor = true;
            // 
            // label4
            // 
            label4.AutoSize = true;
            label4.Location = new Point(27, 162);
            label4.Name = "label4";
            label4.Size = new Size(55, 15);
            label4.TabIndex = 9;
            label4.Text = "休憩時間";
            // 
            // designGroupBox
            // 
            designGroupBox.Controls.Add(backgroundCategoryComboBox);
            designGroupBox.Controls.Add(backgroundPresetComboBox);
            designGroupBox.Controls.Add(backgroundImageTextBox);
            designGroupBox.Controls.Add(backgroundImageButton);
            designGroupBox.Location = new Point(12, 223);
            designGroupBox.Name = "designGroupBox";
            designGroupBox.Size = new Size(390, 112);
            designGroupBox.TabIndex = 12;
            designGroupBox.TabStop = false;
            designGroupBox.Text = "デザイン";
            // 
            // backgroundCategoryComboBox
            // 
            backgroundCategoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            backgroundCategoryComboBox.FormattingEnabled = true;
            backgroundCategoryComboBox.Location = new Point(12, 22);
            backgroundCategoryComboBox.Name = "backgroundCategoryComboBox";
            backgroundCategoryComboBox.Size = new Size(105, 23);
            backgroundCategoryComboBox.TabIndex = 0;
            backgroundCategoryComboBox.SelectedIndexChanged += backgroundCategoryComboBox_SelectedIndexChanged;
            // 
            // backgroundPresetComboBox
            // 
            backgroundPresetComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            backgroundPresetComboBox.FormattingEnabled = true;
            backgroundPresetComboBox.Location = new Point(123, 22);
            backgroundPresetComboBox.Name = "backgroundPresetComboBox";
            backgroundPresetComboBox.Size = new Size(253, 23);
            backgroundPresetComboBox.TabIndex = 1;
            backgroundPresetComboBox.SelectedIndexChanged += backgroundPresetComboBox_SelectedIndexChanged;
            // 
            // backgroundImageTextBox
            // 
            backgroundImageTextBox.Location = new Point(12, 57);
            backgroundImageTextBox.Name = "backgroundImageTextBox";
            backgroundImageTextBox.ReadOnly = true;
            backgroundImageTextBox.Size = new Size(185, 23);
            backgroundImageTextBox.TabIndex = 1;
            // 
            // backgroundImageButton
            // 
            backgroundImageButton.Location = new Point(203, 56);
            backgroundImageButton.Name = "backgroundImageButton";
            backgroundImageButton.Size = new Size(90, 25);
            backgroundImageButton.TabIndex = 2;
            backgroundImageButton.Text = "画像を選択";
            backgroundImageButton.UseVisualStyleBackColor = true;
            backgroundImageButton.Click += backgroundImageButton_Click;
            // 
            // okButton
            // 
            okButton.Location = new Point(315, 862);
            okButton.Name = "okButton";
            okButton.Size = new Size(90, 30);
            okButton.TabIndex = 16;
            okButton.Text = "OK";
            okButton.UseVisualStyleBackColor = true;
            okButton.Click += okButton_Click;
            // 
            // propertiesGroupBox
            // 
            propertiesGroupBox.Location = new Point(12, 773);
            propertiesGroupBox.Name = "propertiesGroupBox";
            propertiesGroupBox.Size = new Size(390, 78);
            propertiesGroupBox.TabIndex = 18;
            propertiesGroupBox.TabStop = false;
            propertiesGroupBox.Text = "プロパティ";
            // 
            // propertiesButton
            // 
            propertiesButton.Location = new Point(219, 862);
            propertiesButton.Name = "propertiesButton";
            propertiesButton.Size = new Size(90, 30);
            propertiesButton.TabIndex = 17;
            propertiesButton.Text = "記録";
            propertiesButton.UseVisualStyleBackColor = true;
            propertiesButton.Click += propertiesButton_Click;
            // 
            // bgmGroupBox
            // 
            bgmGroupBox.Controls.Add(bgmCheckBox);
            bgmGroupBox.Controls.Add(workBgmLabel);
            bgmGroupBox.Controls.Add(workBgmComboBox);
            bgmGroupBox.Controls.Add(workBgmPathTextBox);
            bgmGroupBox.Controls.Add(workBgmButton);
            bgmGroupBox.Controls.Add(breakBgmLabel);
            bgmGroupBox.Controls.Add(breakBgmComboBox);
            bgmGroupBox.Controls.Add(breakBgmPathTextBox);
            bgmGroupBox.Controls.Add(breakBgmButton);
            bgmGroupBox.Location = new Point(12, 343);
            bgmGroupBox.Name = "bgmGroupBox";
            bgmGroupBox.Size = new Size(390, 190);
            bgmGroupBox.TabIndex = 13;
            bgmGroupBox.TabStop = false;
            bgmGroupBox.Text = "BGM";
            // 
            // bgmCheckBox
            // 
            bgmCheckBox.AutoSize = true;
            bgmCheckBox.Location = new Point(12, 22);
            bgmCheckBox.Name = "bgmCheckBox";
            bgmCheckBox.Size = new Size(165, 19);
            bgmCheckBox.TabIndex = 0;
            bgmCheckBox.Text = "BGMの再生（MP3/WAV）";
            bgmCheckBox.UseVisualStyleBackColor = true;
            bgmCheckBox.CheckedChanged += bgmCheckBox_CheckedChanged;
            // 
            // workBgmLabel
            // 
            workBgmLabel.AutoSize = true;
            workBgmLabel.Location = new Point(12, 50);
            workBgmLabel.Name = "workBgmLabel";
            workBgmLabel.Size = new Size(31, 15);
            workBgmLabel.TabIndex = 1;
            workBgmLabel.Text = "作業";
            // 
            // workBgmComboBox
            // 
            workBgmComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            workBgmComboBox.FormattingEnabled = true;
            workBgmComboBox.Location = new Point(80, 46);
            workBgmComboBox.Name = "workBgmComboBox";
            workBgmComboBox.Size = new Size(296, 23);
            workBgmComboBox.TabIndex = 2;
            workBgmComboBox.SelectedIndexChanged += audioPreset_SelectedIndexChanged;
            // 
            // workBgmPathTextBox
            // 
            workBgmPathTextBox.Location = new Point(12, 75);
            workBgmPathTextBox.Name = "workBgmPathTextBox";
            workBgmPathTextBox.ReadOnly = true;
            workBgmPathTextBox.Size = new Size(273, 23);
            workBgmPathTextBox.TabIndex = 3;
            // 
            // workBgmButton
            // 
            workBgmButton.Location = new Point(291, 74);
            workBgmButton.Name = "workBgmButton";
            workBgmButton.Size = new Size(85, 25);
            workBgmButton.TabIndex = 4;
            workBgmButton.Text = "ファイル選択";
            workBgmButton.UseVisualStyleBackColor = true;
            workBgmButton.Click += workBgmButton_Click;
            // 
            // breakBgmLabel
            // 
            breakBgmLabel.AutoSize = true;
            breakBgmLabel.Location = new Point(12, 117);
            breakBgmLabel.Name = "breakBgmLabel";
            breakBgmLabel.Size = new Size(31, 15);
            breakBgmLabel.TabIndex = 5;
            breakBgmLabel.Text = "休憩";
            // 
            // breakBgmComboBox
            // 
            breakBgmComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            breakBgmComboBox.FormattingEnabled = true;
            breakBgmComboBox.Location = new Point(80, 113);
            breakBgmComboBox.Name = "breakBgmComboBox";
            breakBgmComboBox.Size = new Size(296, 23);
            breakBgmComboBox.TabIndex = 6;
            breakBgmComboBox.SelectedIndexChanged += audioPreset_SelectedIndexChanged;
            // 
            // breakBgmPathTextBox
            // 
            breakBgmPathTextBox.Location = new Point(12, 142);
            breakBgmPathTextBox.Name = "breakBgmPathTextBox";
            breakBgmPathTextBox.ReadOnly = true;
            breakBgmPathTextBox.Size = new Size(273, 23);
            breakBgmPathTextBox.TabIndex = 7;
            // 
            // breakBgmButton
            // 
            breakBgmButton.Location = new Point(291, 141);
            breakBgmButton.Name = "breakBgmButton";
            breakBgmButton.Size = new Size(85, 25);
            breakBgmButton.TabIndex = 8;
            breakBgmButton.Text = "ファイル選択";
            breakBgmButton.UseVisualStyleBackColor = true;
            breakBgmButton.Click += breakBgmButton_Click;
            // 
            // ambientSoundGroupBox
            // 
            ambientSoundGroupBox.Controls.Add(ambientSoundCheckBox);
            ambientSoundGroupBox.Controls.Add(ambientSoundComboBox);
            ambientSoundGroupBox.Controls.Add(ambientSoundPathTextBox);
            ambientSoundGroupBox.Controls.Add(ambientSoundButton);
            ambientSoundGroupBox.Controls.Add(ambientSoundVolumeTrackBar);
            ambientSoundGroupBox.Controls.Add(ambientSoundVolumeLabel);
            ambientSoundGroupBox.Location = new Point(12, 541);
            ambientSoundGroupBox.Name = "ambientSoundGroupBox";
            ambientSoundGroupBox.Size = new Size(390, 132);
            ambientSoundGroupBox.TabIndex = 19;
            ambientSoundGroupBox.TabStop = false;
            ambientSoundGroupBox.Text = "環境音（BGMに重ねて再生）";
            // 
            // ambientSoundCheckBox
            // 
            ambientSoundCheckBox.AutoSize = true;
            ambientSoundCheckBox.Location = new Point(12, 22);
            ambientSoundCheckBox.Name = "ambientSoundCheckBox";
            ambientSoundCheckBox.Size = new Size(95, 19);
            ambientSoundCheckBox.TabIndex = 0;
            ambientSoundCheckBox.Text = "環境音を再生";
            ambientSoundCheckBox.UseVisualStyleBackColor = true;
            ambientSoundCheckBox.CheckedChanged += ambientSoundCheckBox_CheckedChanged;
            // 
            // ambientSoundComboBox
            // 
            ambientSoundComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            ambientSoundComboBox.FormattingEnabled = true;
            ambientSoundComboBox.Location = new Point(12, 48);
            ambientSoundComboBox.Name = "ambientSoundComboBox";
            ambientSoundComboBox.Size = new Size(205, 23);
            ambientSoundComboBox.TabIndex = 1;
            ambientSoundComboBox.SelectedIndexChanged += audioPreset_SelectedIndexChanged;
            // 
            // ambientSoundPathTextBox
            // 
            ambientSoundPathTextBox.Location = new Point(12, 74);
            ambientSoundPathTextBox.Name = "ambientSoundPathTextBox";
            ambientSoundPathTextBox.ReadOnly = true;
            ambientSoundPathTextBox.Size = new Size(273, 23);
            ambientSoundPathTextBox.TabIndex = 2;
            // 
            // ambientSoundButton
            // 
            ambientSoundButton.Location = new Point(291, 47);
            ambientSoundButton.Name = "ambientSoundButton";
            ambientSoundButton.Size = new Size(85, 25);
            ambientSoundButton.TabIndex = 3;
            ambientSoundButton.Text = "ファイル選択";
            ambientSoundButton.UseVisualStyleBackColor = true;
            ambientSoundButton.Click += ambientSoundButton_Click;
            // 
            // ambientSoundVolumeTrackBar
            // 
            ambientSoundVolumeTrackBar.LargeChange = 10;
            ambientSoundVolumeTrackBar.Location = new Point(8, 98);
            ambientSoundVolumeTrackBar.Maximum = 100;
            ambientSoundVolumeTrackBar.Name = "ambientSoundVolumeTrackBar";
            ambientSoundVolumeTrackBar.Size = new Size(288, 45);
            ambientSoundVolumeTrackBar.TabIndex = 4;
            ambientSoundVolumeTrackBar.TickFrequency = 10;
            ambientSoundVolumeTrackBar.Value = 25;
            ambientSoundVolumeTrackBar.ValueChanged += ambientSoundVolumeTrackBar_ValueChanged;
            // 
            // ambientSoundVolumeLabel
            // 
            ambientSoundVolumeLabel.AutoSize = true;
            ambientSoundVolumeLabel.Location = new Point(300, 108);
            ambientSoundVolumeLabel.Name = "ambientSoundVolumeLabel";
            ambientSoundVolumeLabel.Size = new Size(59, 15);
            ambientSoundVolumeLabel.TabIndex = 5;
            ambientSoundVolumeLabel.Text = "音量: 25%";
            // 
            // soundGroupBox
            // 
            soundGroupBox.Controls.Add(completionSoundComboBox);
            soundGroupBox.Location = new Point(12, 681);
            soundGroupBox.Name = "soundGroupBox";
            soundGroupBox.Size = new Size(390, 82);
            soundGroupBox.TabIndex = 14;
            soundGroupBox.TabStop = false;
            soundGroupBox.Text = "タイマー終了音（WAV）";
            // 
            // completionSoundComboBox
            // 
            completionSoundComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            completionSoundComboBox.FormattingEnabled = true;
            completionSoundComboBox.Location = new Point(12, 32);
            completionSoundComboBox.Name = "completionSoundComboBox";
            completionSoundComboBox.Size = new Size(364, 23);
            completionSoundComboBox.TabIndex = 0;
            completionSoundComboBox.SelectedIndexChanged += audioPreset_SelectedIndexChanged;
            // 
            // dateTimePicker2
            // 
            dateTimePicker2.CustomFormat = "HH:mm:ss";
            dateTimePicker2.Format = DateTimePickerFormat.Custom;
            dateTimePicker2.Location = new Point(27, 180);
            dateTimePicker2.Name = "dateTimePicker2";
            dateTimePicker2.ShowUpDown = true;
            dateTimePicker2.Size = new Size(72, 23);
            dateTimePicker2.TabIndex = 8;
            dateTimePicker2.ValueChanged += dateTimePicker2_ValueChanged;
            // 
            // groupBox1
            // 
            groupBox1.Location = new Point(12, 5);
            groupBox1.Name = "groupBox1";
            groupBox1.Size = new Size(390, 212);
            groupBox1.TabIndex = 14;
            groupBox1.TabStop = false;
            groupBox1.Text = "タイマー";
            // 
            // Form2
            // 
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(419, 380);
            Controls.Add(okButton);
            Controls.Add(propertiesButton);
            Controls.Add(propertiesGroupBox);
            Controls.Add(soundGroupBox);
            Controls.Add(ambientSoundGroupBox);
            Controls.Add(dateTimePicker2);
            Controls.Add(bgmGroupBox);
            Controls.Add(designGroupBox);
            Controls.Add(checkBox5);
            Controls.Add(checkBox4);
            Controls.Add(label4);
            Controls.Add(checkBox3);
            Controls.Add(checkBox2);
            Controls.Add(checkBox1);
            Controls.Add(button2);
            Controls.Add(button1);
            Controls.Add(label3);
            Controls.Add(dateTimePicker1);
            Controls.Add(label1);
            Controls.Add(groupBox1);
            Name = "Form2";
            Text = "設定";
            designGroupBox.ResumeLayout(false);
            designGroupBox.PerformLayout();
            bgmGroupBox.ResumeLayout(false);
            bgmGroupBox.PerformLayout();
            ambientSoundGroupBox.ResumeLayout(false);
            ambientSoundGroupBox.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)ambientSoundVolumeTrackBar).EndInit();
            soundGroupBox.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Label label1;
        private DateTimePicker dateTimePicker1;
        private Label label3;
        private Button button1;
        private Button button2;
        private CheckBox checkBox1;
        private CheckBox checkBox2;
        private CheckBox checkBox3;
        private CheckBox checkBox4;
        private CheckBox checkBox5;
        private Label label4;
        private GroupBox designGroupBox;
        private ComboBox backgroundCategoryComboBox;
        private ComboBox backgroundPresetComboBox;
        private TextBox backgroundImageTextBox;
        private Button backgroundImageButton;
        private Button okButton;
        private GroupBox propertiesGroupBox;
        private Button propertiesButton;
        private GroupBox bgmGroupBox;
        private CheckBox bgmCheckBox;
        private GroupBox ambientSoundGroupBox;
        private CheckBox ambientSoundCheckBox;
        private ComboBox ambientSoundComboBox;
        private TextBox ambientSoundPathTextBox;
        private Button ambientSoundButton;
        private TrackBar ambientSoundVolumeTrackBar;
        private Label ambientSoundVolumeLabel;
        private Label workBgmLabel;
        private ComboBox workBgmComboBox;
        private TextBox workBgmPathTextBox;
        private Button workBgmButton;
        private Label breakBgmLabel;
        private ComboBox breakBgmComboBox;
        private TextBox breakBgmPathTextBox;
        private Button breakBgmButton;
        private GroupBox soundGroupBox;
        private ComboBox completionSoundComboBox;
        private DateTimePicker dateTimePicker2;
        private GroupBox groupBox1;
    }
}