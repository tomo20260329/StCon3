using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Text.Json;
using System.Windows.Forms;

namespace StudyControl3
{
    public partial class Form2 : Form
    {
        public event EventHandler? StartRequested;
        public event EventHandler? StopRequested;
        public event EventHandler? ResetRequested;
        public event EventHandler? TimerDisplayChanged;
        public event EventHandler? ApplyRequested;

        private bool isLoadingPreferences;
        private bool savedTimerRunning;
        private int savedRemainingSeconds;
        private bool savedBreakPhase;
        private string PreferencesPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "StudyControl3",
            "settings.json");

        public TimeSpan WorkDuration => dateTimePicker1.Value.TimeOfDay;
        public TimeSpan BreakDuration => dateTimePicker2.Value.TimeOfDay;
        public bool RepeatTimer => checkBox1.Checked;
        public bool IncludeBreak => checkBox2.Checked;
        public bool TimerDisplayEnabled => checkBox3.Checked;
        public bool WorkCompletionSoundEnabled => checkBox4.Checked;
        public bool BreakCompletionSoundEnabled => checkBox5.Checked;
        public string BackgroundImagePath => backgroundImageTextBox.Text;
        public string BackgroundCategory => backgroundCategoryComboBox.SelectedItem as string ?? "カスタム";
        public string BackgroundChoice => backgroundPresetComboBox.SelectedItem as string ?? string.Empty;
        public string BackgroundTheme => BackgroundCategory == "窓"
            ? $"窓:{BackgroundChoice}"
            : BackgroundChoice == "テーマを選択" ? string.Empty : BackgroundChoice;
        public Color BackgroundColor => BackgroundTheme switch
        {
            "窓:晴れ" => Color.FromArgb(113, 190, 232),
            "窓:曇り" => Color.FromArgb(154, 177, 190),
            "窓:雨" => Color.FromArgb(104, 139, 165),
            "窓:雪" => Color.FromArgb(187, 211, 226),
            "クラシック: 花" => Color.FromArgb(244, 235, 214),
            "クラシック: 草原" => Color.FromArgb(188, 224, 232),
            "クラシック: 雨" => Color.FromArgb(177, 201, 212),
            "クラシック: 雲" => Color.FromArgb(194, 219, 231),
            "クラシック: 雪" => Color.FromArgb(224, 235, 240),
            "クラシック: 桜" => Color.FromArgb(250, 235, 238),
            "クラシック: 紅葉" => Color.FromArgb(239, 226, 205),
            "クラシック: 金木犀" => Color.FromArgb(250, 244, 226),
            "クラシック: コスモス" => Color.FromArgb(241, 234, 244),
            "クラシック: 森林" => Color.FromArgb(27, 62, 51),
            "クラシック: 夜景" => Color.FromArgb(31, 43, 69),
            _ => SystemColors.Control
        };
        public string CompletionSoundPath => GetSelectedPresetPath(completionSoundComboBox, "Completion");
        public string WorkBgmPath => workBgmPathTextBox.Text;
        public string BreakBgmPath => breakBgmPathTextBox.Text;
        public bool BgmEnabled => bgmCheckBox.Checked;
        public string AmbientSoundPath => ambientSoundPathTextBox.Text;
        public bool AmbientSoundEnabled => ambientSoundCheckBox.Checked;
        public int AmbientSoundVolumePercent => ambientSoundVolumeTrackBar.Value;
        public bool WasTimerRunning => savedTimerRunning;
        public TimeSpan SavedRemaining => TimeSpan.FromSeconds(savedRemainingSeconds);
        public bool WasBreakPhase => savedBreakPhase;
        public int SavedCycleNumber { get; private set; } = 1;
        public long TotalWorkSeconds { get; private set; }
        private readonly Dictionary<string, long> dailyWorkSeconds = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> dailyWorkMemos = new(StringComparer.Ordinal);
        private readonly Dictionary<string, string> dailyTodos = new(StringComparer.Ordinal);

        public void SaveTimerState(bool isRunning, TimeSpan remaining, bool isBreak, int cycleNumber = 1, bool countWorkSecond = false)
        {
            savedTimerRunning = isRunning;
            savedRemainingSeconds = Math.Max(0, (int)Math.Ceiling(remaining.TotalSeconds));
            savedBreakPhase = isBreak;
            SavedCycleNumber = Math.Max(1, cycleNumber);
            if (countWorkSecond && !isBreak)
            {
                TotalWorkSeconds++;
                var dateKey = DateTime.Today.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
                dailyWorkSeconds[dateKey] = dailyWorkSeconds.TryGetValue(dateKey, out var seconds) ? seconds + 1 : 1;
            }
            SavePreferences();
        }

        public void SetTimerRunning(bool isRunning)
        {
            button1.Text = isRunning ? "停止" : "スタート";
        }

        public IReadOnlyDictionary<string, long> GetDailyWorkHistory() => new Dictionary<string, long>(dailyWorkSeconds, StringComparer.Ordinal);
        public IReadOnlyDictionary<string, string> GetDailyWorkMemos() => new Dictionary<string, string>(dailyWorkMemos, StringComparer.Ordinal);
        public IReadOnlyDictionary<string, string> GetDailyTodos() => new Dictionary<string, string>(dailyTodos, StringComparer.Ordinal);

        public void SaveDailyTodo(string dateKey, string todo)
        {
            if (!DateOnly.TryParseExact(dateKey, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(todo))
            {
                dailyTodos.Remove(dateKey);
            }
            else
            {
                dailyTodos[dateKey] = todo;
            }
            SavePreferences();
        }

        public void SaveDailyWorkMemo(string dateKey, string memo)
        {
            if (!dailyWorkSeconds.ContainsKey(dateKey))
            {
                return;
            }

            dailyWorkMemos[dateKey] = memo;
            SavePreferences();
        }

        public Form2()
        {
            InitializeComponent();
            InitializePropertiesSummary();
            var workingArea = Screen.FromPoint(Cursor.Position).WorkingArea;
            AutoScroll = true;
            AutoScrollMinSize = new Size(427, 905);
            ClientSize = new Size(
                Math.Min(427, Math.Max(320, workingArea.Width - 32)),
                Math.Min(780, Math.Max(320, workingArea.Height - 96)));
            StartPosition = FormStartPosition.CenterScreen;
            isLoadingPreferences = true;
            InitializeTimePicker(dateTimePicker1);
            InitializeTimePicker(dateTimePicker2);
            backgroundCategoryComboBox.Items.AddRange(new object[] { "カスタム", "窓" });
            backgroundCategoryComboBox.SelectedIndex = 0;
            PopulateBackgroundOptions("カスタム");
            PopulateAudioPresets(completionSoundComboBox, "Completion");
            PopulateAudioPresets(workBgmComboBox, "BGM");
            PopulateAudioPresets(breakBgmComboBox, "BGM");
            PopulateAudioPresets(ambientSoundComboBox, "Ambience");
            isLoadingPreferences = false;
            LoadPreferences();
            dateTimePicker1.ValueChanged += preferencesChanged;
            dateTimePicker2.ValueChanged += preferencesChanged;
            checkBox1.CheckedChanged += preferencesChanged;
            checkBox2.CheckedChanged += preferencesChanged;
            checkBox4.CheckedChanged += preferencesChanged;
            checkBox5.CheckedChanged += preferencesChanged;
        }

        private void InitializePropertiesSummary()
        {
            var applicationIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath)
                ?? (Icon)SystemIcons.Application.Clone();
            try
            {
                propertiesGroupBox.Controls.Add(new PictureBox
                {
                    Location = new Point(14, 22),
                    Size = new Size(48, 48),
                    SizeMode = PictureBoxSizeMode.CenterImage,
                    Image = applicationIcon.ToBitmap()
                });
            }
            finally
            {
                applicationIcon.Dispose();
            }

            propertiesGroupBox.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(76, 21),
                Font = new Font(Font, FontStyle.Bold),
                Text = "StudyControl3"
            });
            propertiesGroupBox.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(76, 39),
                Text = "StudyControl3 略してStCon3(スタコン3)"
            });
            propertiesGroupBox.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(76, 57),
                Text = "制作者 : かさめ kasame"
            });
        }

        private void preferencesChanged(object? sender, EventArgs e)
        {
            SavePreferences();
        }

        private void LoadPreferences()
        {
            if (!File.Exists(PreferencesPath))
            {
                return;
            }

            try
            {
                var json = File.ReadAllText(PreferencesPath);
                var preferences = JsonSerializer.Deserialize<FormPreferences>(json);
                if (preferences is null)
                {
                    return;
                }

                isLoadingPreferences = true;
                dateTimePicker1.Value = DateTime.Today.AddSeconds(Math.Clamp(preferences.WorkSeconds, 0, 86399));
                dateTimePicker2.Value = DateTime.Today.AddSeconds(Math.Clamp(preferences.BreakSeconds, 0, 86399));
                checkBox1.Checked = preferences.RepeatTimer;
                checkBox2.Checked = preferences.IncludeBreak;
                checkBox3.Checked = preferences.TimerDisplayEnabled;
                checkBox4.Checked = preferences.WorkCompletionSoundEnabled;
                checkBox5.Checked = preferences.BreakCompletionSoundEnabled;
                bgmCheckBox.Checked = preferences.BgmEnabled;
                ambientSoundCheckBox.Checked = preferences.AmbientSoundEnabled;
                ambientSoundVolumeTrackBar.Value = Math.Clamp(preferences.AmbientSoundVolumePercent, ambientSoundVolumeTrackBar.Minimum, ambientSoundVolumeTrackBar.Maximum);
                ambientSoundVolumeLabel.Text = $"音量: {ambientSoundVolumeTrackBar.Value}%";
                SelectAudioPreset(completionSoundComboBox, preferences.CompletionSoundPreset);
                SelectAudioPreset(ambientSoundComboBox, preferences.AmbientSoundPreset);
                ambientSoundPathTextBox.Text = string.IsNullOrWhiteSpace(preferences.AmbientSoundPath)
                    ? GetSelectedPresetPath(ambientSoundComboBox, "Ambience")
                    : preferences.AmbientSoundPath;
                SelectPresetForPath(ambientSoundComboBox, ambientSoundPathTextBox.Text);
                SelectAudioPreset(workBgmComboBox, preferences.WorkBgmPreset);
                SelectAudioPreset(breakBgmComboBox, preferences.BreakBgmPreset);
                workBgmPathTextBox.Text = GetSavedBgmPath(preferences.WorkBgmPath, preferences.WorkBgmPaths, preferences.SelectedBgmCycleNumber);
                if (string.IsNullOrWhiteSpace(workBgmPathTextBox.Text))
                {
                    workBgmPathTextBox.Text = GetSelectedPresetPath(workBgmComboBox, "BGM");
                }
                breakBgmPathTextBox.Text = GetSavedBgmPath(preferences.BreakBgmPath, preferences.BreakBgmPaths, preferences.SelectedBgmCycleNumber);
                if (string.IsNullOrWhiteSpace(breakBgmPathTextBox.Text))
                {
                    breakBgmPathTextBox.Text = GetSelectedPresetPath(breakBgmComboBox, "BGM");
                }
                SelectPresetForPath(workBgmComboBox, workBgmPathTextBox.Text);
                SelectPresetForPath(breakBgmComboBox, breakBgmPathTextBox.Text);
                SavedCycleNumber = Math.Max(1, preferences.CycleNumber);
                TotalWorkSeconds = Math.Max(0, preferences.TotalWorkSeconds);
                dailyWorkSeconds.Clear();
                foreach (var entry in preferences.DailyWorkSeconds ?? new Dictionary<string, long>())
                {
                    if (entry.Value > 0 && DateOnly.TryParseExact(entry.Key, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _))
                    {
                        dailyWorkSeconds[entry.Key] = entry.Value;
                    }
                }
                dailyWorkMemos.Clear();
                foreach (var entry in preferences.DailyWorkMemos ?? new Dictionary<string, string>())
                {
                    if (dailyWorkSeconds.ContainsKey(entry.Key))
                    {
                        dailyWorkMemos[entry.Key] = entry.Value ?? string.Empty;
                    }
                }
                dailyTodos.Clear();
                foreach (var entry in preferences.DailyTodos ?? new Dictionary<string, string>())
                {
                    if (DateOnly.TryParseExact(entry.Key, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out _) && !string.IsNullOrWhiteSpace(entry.Value))
                    {
                        dailyTodos[entry.Key] = entry.Value;
                    }
                }
                savedTimerRunning = preferences.TimerRunning;
                savedRemainingSeconds = Math.Clamp(preferences.RemainingSeconds, 0, 86399);
                savedBreakPhase = preferences.IsBreakPhase;
                backgroundImageTextBox.Text = preferences.BackgroundImagePath;
                var savedCategory = preferences.BackgroundCategoryName;
                var savedChoice = preferences.BackgroundChoiceName;
                if (savedCategory == "自然")
                {
                    savedCategory = "カスタム";
                    savedChoice = "テーマを選択";
                }
                else if (savedCategory is "まち" or "天気")
                {
                    savedCategory = "窓";
                    if (preferences.BackgroundCategoryName != "天気" || savedChoice is not ("晴れ" or "曇り" or "雨" or "雪"))
                    {
                        savedChoice = "晴れ";
                    }
                }
                var categoryIndex = backgroundCategoryComboBox.Items.IndexOf(savedCategory);
                backgroundCategoryComboBox.SelectedIndex = categoryIndex >= 0 ? categoryIndex : 0;
                PopulateBackgroundOptions(BackgroundCategory);
                if (string.IsNullOrWhiteSpace(savedChoice) && BackgroundCategory == "カスタム")
                {
                    savedChoice = NormalizeBackgroundTheme(preferences.BackgroundThemeName);
                    if (string.IsNullOrWhiteSpace(savedChoice))
                    {
                        var legacyIndex = GetLegacyBackgroundPresetIndex(preferences.BackgroundPresetIndex);
                        savedChoice = legacyIndex > 0 && legacyIndex < backgroundPresetComboBox.Items.Count
                            ? backgroundPresetComboBox.Items[legacyIndex] as string ?? string.Empty
                            : string.Empty;
                    }
                }
                var savedChoiceIndex = string.IsNullOrWhiteSpace(savedChoice)
                    ? 0
                    : backgroundPresetComboBox.Items.IndexOf(savedChoice);
                backgroundPresetComboBox.SelectedIndex = savedChoiceIndex >= 0 ? savedChoiceIndex : 0;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
            {
                MessageBox.Show($"保存済みの設定を読み込めませんでした。\\n{ex.Message}", "設定読み込みエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                isLoadingPreferences = false;
            }
        }

        private void SavePreferences()
        {
            if (isLoadingPreferences)
            {
                return;
            }

            var preferences = new FormPreferences
            {
                WorkSeconds = (int)WorkDuration.TotalSeconds,
                BreakSeconds = (int)BreakDuration.TotalSeconds,
                RepeatTimer = RepeatTimer,
                IncludeBreak = IncludeBreak,
                TimerDisplayEnabled = TimerDisplayEnabled,
                WorkCompletionSoundEnabled = WorkCompletionSoundEnabled,
                BreakCompletionSoundEnabled = BreakCompletionSoundEnabled,
                BackgroundImagePath = BackgroundImagePath,
                BackgroundCategoryName = BackgroundCategory,
                BackgroundChoiceName = BackgroundChoice,
                BackgroundPresetIndex = backgroundCategoryComboBox.SelectedIndex == 0 ? backgroundPresetComboBox.SelectedIndex : 0,
                BackgroundThemeName = BackgroundTheme,
                CompletionSoundPreset = SelectedPresetName(completionSoundComboBox),
                WorkBgmPreset = SelectedPresetName(workBgmComboBox),
                BreakBgmPreset = SelectedPresetName(breakBgmComboBox),
                WorkBgmPath = WorkBgmPath,
                BreakBgmPath = BreakBgmPath,
                AmbientSoundPath = AmbientSoundPath,
                AmbientSoundPreset = SelectedPresetName(ambientSoundComboBox),
                AmbientSoundEnabled = AmbientSoundEnabled,
                AmbientSoundVolumePercent = AmbientSoundVolumePercent,
                CycleNumber = SavedCycleNumber,
                TotalWorkSeconds = TotalWorkSeconds,
                DailyWorkSeconds = new Dictionary<string, long>(dailyWorkSeconds, StringComparer.Ordinal),
                DailyWorkMemos = new Dictionary<string, string>(dailyWorkMemos, StringComparer.Ordinal),
                DailyTodos = new Dictionary<string, string>(dailyTodos, StringComparer.Ordinal),
                BgmEnabled = BgmEnabled,
                TimerRunning = savedTimerRunning,
                RemainingSeconds = savedRemainingSeconds,
                IsBreakPhase = savedBreakPhase
            };

            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(PreferencesPath)!);
                File.WriteAllText(PreferencesPath, JsonSerializer.Serialize(preferences));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                MessageBox.Show($"設定を保存できませんでした。\\n{ex.Message}", "設定保存エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private sealed class FormPreferences
        {
            public int WorkSeconds { get; set; }
            public int BreakSeconds { get; set; }
            public bool RepeatTimer { get; set; }
            public bool IncludeBreak { get; set; }
            public bool TimerDisplayEnabled { get; set; } = true;
            public bool WorkCompletionSoundEnabled { get; set; }
            public bool BreakCompletionSoundEnabled { get; set; }
            public string BackgroundImagePath { get; set; } = string.Empty;
            public string BackgroundCategoryName { get; set; } = string.Empty;
            public string BackgroundChoiceName { get; set; } = string.Empty;
            public string BackgroundThemeName { get; set; } = string.Empty;
            public int BackgroundPresetIndex { get; set; }
            public string CompletionSoundPreset { get; set; } = string.Empty;
            public string WorkBgmPreset { get; set; } = string.Empty;
            public string BreakBgmPreset { get; set; } = string.Empty;
            public string WorkBgmPath { get; set; } = string.Empty;
            public string BreakBgmPath { get; set; } = string.Empty;
            public string AmbientSoundPath { get; set; } = string.Empty;
            public string AmbientSoundPreset { get; set; } = string.Empty;
            public bool AmbientSoundEnabled { get; set; }
            public int AmbientSoundVolumePercent { get; set; } = 25;
            public Dictionary<int, string> WorkBgmPaths { get; set; } = new();
            public Dictionary<int, string> BreakBgmPaths { get; set; } = new();
            public int CycleNumber { get; set; } = 1;
            public int SelectedBgmCycleNumber { get; set; } = 1;
            public bool BgmEnabled { get; set; }
            public bool TimerRunning { get; set; }
            public int RemainingSeconds { get; set; }
            public bool IsBreakPhase { get; set; }
            public long TotalWorkSeconds { get; set; }
            public Dictionary<string, long> DailyWorkSeconds { get; set; } = new(StringComparer.Ordinal);
            public Dictionary<string, string> DailyWorkMemos { get; set; } = new(StringComparer.Ordinal);
            public Dictionary<string, string> DailyTodos { get; set; } = new(StringComparer.Ordinal);
        }

        private void backgroundCategoryComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (isLoadingPreferences)
            {
                return;
            }

            backgroundImageTextBox.Clear();
            PopulateBackgroundOptions(BackgroundCategory);
            SavePreferences();
        }

        private void backgroundPresetComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (isLoadingPreferences)
            {
                return;
            }

            backgroundImageTextBox.Clear();
            SavePreferences();
        }

        private void PopulateBackgroundOptions(string category)
        {
            backgroundPresetComboBox.Items.Clear();
            if (category == "カスタム")
            {
                backgroundPresetComboBox.Items.AddRange(new object[]
                {
                    "テーマを選択", "クラシック: 花", "クラシック: 草原", "クラシック: 雨", "クラシック: 雲", "クラシック: 雪",
                    "クラシック: 桜", "クラシック: 紅葉", "クラシック: 金木犀", "クラシック: コスモス",
                    "クラシック: 森林", "クラシック: 夜景"
                });
            }
            else if (category == "窓")
            {
                backgroundPresetComboBox.Items.AddRange(new object[] { "晴れ", "曇り", "雨", "雪" });
            }

            if (backgroundPresetComboBox.Items.Count > 0)
            {
                backgroundPresetComboBox.SelectedIndex = 0;
            }
        }

        private string NormalizeBackgroundTheme(string themeName) => themeName switch
        {
            "クラシック: 花（ベージュ）" => "クラシック: 花",
            "クラシック: 草原（水色）" => "クラシック: 草原",
            "クラシック: 森林（深緑）" => "クラシック: 森林",
            "星空" or "クラシック: 夜空" or "クラシック: 夜空（紺）" => "クラシック: 夜景",
            _ => themeName
        };

        private static int GetLegacyBackgroundPresetIndex(int legacyIndex) => legacyIndex switch
        {
            6 => 1,
            7 => 2,
            8 => 3,
            9 => 4,
            10 => 5,
            11 => 6,
            12 => 7,
            13 => 8,
            14 => 9,
            15 => 10,
            16 => 11,
            _ => 0
        };

        private void startButton_Click(object sender, EventArgs e)
        {
            if (button1.Text == "停止")
            {
                StopRequested?.Invoke(this, EventArgs.Empty);
            }
            else
            {
                StartRequested?.Invoke(this, EventArgs.Empty);
            }
        }

        private void timerDisplayCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SavePreferences();
        }

        private void resetButton_Click(object sender, EventArgs e)
        {
            dateTimePicker1.Value = DateTime.Today;
            dateTimePicker2.Value = DateTime.Today;
            SavePreferences();
            ResetRequested?.Invoke(this, EventArgs.Empty);
        }

        private void backgroundImageButton_Click(object sender, EventArgs e)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "画像ファイル|*.bmp;*.jpg;*.jpeg;*.png;*.gif;*.tif;*.tiff|すべてのファイル|*.*",
                Title = "Form1の背景画像を選択"
            };

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                backgroundCategoryComboBox.SelectedIndex = 0;
                backgroundPresetComboBox.SelectedIndex = 0;
                backgroundImageTextBox.Text = dialog.FileName;
                SavePreferences();
            }
        }

        private void audioPreset_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (isLoadingPreferences)
            {
                return;
            }

            if (sender == workBgmComboBox)
            {
                workBgmPathTextBox.Text = GetSelectedPresetPath(workBgmComboBox, "BGM");
            }
            else if (sender == breakBgmComboBox)
            {
                breakBgmPathTextBox.Text = GetSelectedPresetPath(breakBgmComboBox, "BGM");
            }
            else if (sender == ambientSoundComboBox)
            {
                ambientSoundPathTextBox.Text = GetSelectedPresetPath(ambientSoundComboBox, "Ambience");
            }

            SavePreferences();
        }

        private static string GetSavedBgmPath(string savedPath, Dictionary<int, string> oldCyclePaths, int oldSelectedCycle)
        {
            if (!string.IsNullOrWhiteSpace(savedPath))
            {
                return savedPath;
            }

            return oldCyclePaths.TryGetValue(oldSelectedCycle, out var selectedCyclePath)
                ? selectedCyclePath
                : oldCyclePaths.TryGetValue(1, out var firstCyclePath) ? firstCyclePath : string.Empty;
        }

        private static void SelectPresetForPath(ComboBox comboBox, string path)
        {
            var presetName = string.IsNullOrWhiteSpace(path) ? "(なし)" : Path.GetFileName(path);
            var index = comboBox.Items.IndexOf(presetName);
            comboBox.SelectedIndex = index >= 0 ? index : 0;
        }

        private void workBgmButton_Click(object sender, EventArgs e)
        {
            SelectBgmFile(workBgmComboBox, workBgmPathTextBox, "作業BGMを選択");
        }

        private void breakBgmButton_Click(object sender, EventArgs e)
        {
            SelectBgmFile(breakBgmComboBox, breakBgmPathTextBox, "休憩BGMを選択");
        }

        private void SelectBgmFile(ComboBox presetComboBox, TextBox pathTextBox, string title)
        {
            using var dialog = new OpenFileDialog
            {
                Filter = "音声ファイル|*.mp3;*.wav|MP3ファイル|*.mp3|WAVファイル|*.wav|すべてのファイル|*.*",
                Title = title,
                CheckFileExists = true
            };

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            presetComboBox.SelectedIndex = 0;
            pathTextBox.Text = dialog.FileName;
            SavePreferences();
        }

        private void bgmCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SavePreferences();
        }

        private void ambientSoundCheckBox_CheckedChanged(object sender, EventArgs e)
        {
            SavePreferences();
        }

        private void ambientSoundVolumeTrackBar_ValueChanged(object? sender, EventArgs e)
        {
            ambientSoundVolumeLabel.Text = $"音量: {ambientSoundVolumeTrackBar.Value}%";
            SavePreferences();
            ApplyRequested?.Invoke(this, EventArgs.Empty);
        }

        private void ambientSoundButton_Click(object sender, EventArgs e)
        {
            SelectBgmFile(ambientSoundComboBox, ambientSoundPathTextBox, "環境音を選択");
        }

        private void PopulateAudioPresets(ComboBox comboBox, string folderName)
        {
            comboBox.Items.Clear();
            comboBox.Items.Add("(なし)");
            var directory = Path.Combine(AppContext.BaseDirectory, "Sounds", folderName);
            if (Directory.Exists(directory))
            {
                foreach (var path in Directory.EnumerateFiles(directory)
                    .Where(path => Path.GetExtension(path).Equals(".wav", StringComparison.OrdinalIgnoreCase)
                        || Path.GetExtension(path).Equals(".mp3", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(path => Path.GetFileName(path), StringComparer.CurrentCultureIgnoreCase))
                {
                    comboBox.Items.Add(Path.GetFileName(path));
                }
            }
            comboBox.SelectedIndex = 0;
        }

        private static string SelectedPresetName(ComboBox comboBox)
        {
            var name = comboBox.SelectedItem as string;
            return name is not null && name != "(なし)" ? name : string.Empty;
        }

        private static string GetSelectedPresetPath(ComboBox comboBox, string folderName)
        {
            var name = SelectedPresetName(comboBox);
            return string.IsNullOrEmpty(name)
                ? string.Empty
                : Path.Combine(AppContext.BaseDirectory, "Sounds", folderName, name);
        }

        private static void SelectAudioPreset(ComboBox comboBox, string presetName)
        {
            var index = comboBox.Items.IndexOf(presetName);
            comboBox.SelectedIndex = index >= 0 ? index : 0;
        }

        private void okButton_Click(object sender, EventArgs e)
        {
            SavePreferences();
            ApplyRequested?.Invoke(this, EventArgs.Empty);
            Hide();
        }

        private void propertiesButton_Click(object sender, EventArgs e)
        {
            using var properties = new PropertiesForm(
                TotalWorkSeconds,
                GetDailyWorkHistory(),
                GetDailyWorkMemos(),
                SaveDailyWorkMemo,
                GetDailyTodos(),
                SaveDailyTodo);
            properties.ShowDialog(this);
        }

        public void SetBgmEnabled(bool enabled)
        {
            bgmCheckBox.Checked = enabled;
        }

        private static void InitializeTimePicker(DateTimePicker picker)
        {
            picker.Format = DateTimePickerFormat.Custom;
            picker.CustomFormat = "HH:mm:ss";
            picker.ShowUpDown = true;
            picker.Checked = true;
            picker.Value = DateTime.Today;
        }

        private void toolStripTextBox1_Click(object sender, EventArgs e)
        {

        }

        private void toolStripMenuItem1_Click(object sender, EventArgs e)
        {

        }

        private void タイマーToolStripMenuItem_Click(object sender, EventArgs e)
        {

        }

        private void toolStripSeparator1_Click(object sender, EventArgs e)
        {

        }

        private void dateTimePicker2_ValueChanged(object sender, EventArgs e)
        {

        }
    }
}
