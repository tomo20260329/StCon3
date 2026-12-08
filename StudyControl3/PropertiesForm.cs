using System.Diagnostics;
using System.Drawing;
using System.Globalization;

namespace StudyControl3
{
    public sealed class PropertiesForm : Form
    {
        public PropertiesForm(
            long totalWorkSeconds,
            IReadOnlyDictionary<string, long> dailyWorkHistory,
            IReadOnlyDictionary<string, string> dailyWorkMemos,
            Action<string, string> saveDailyWorkMemo,
            IReadOnlyDictionary<string, string> dailyTodos,
            Action<string, string> saveDailyTodo)
        {
            Text = "学習の記録";
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(900, 560);
            MinimizeBox = false;
            MaximizeBox = false;
            ShowInTaskbar = false;
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;

            var todoGroup = new GroupBox
            {
                Text = "やることカレンダー",
                Location = new Point(12, 12),
                Size = new Size(280, 500),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left
            };
            var calendar = new MonthCalendar
            {
                Location = new Point(20, 32),
                MaxSelectionCount = 1,
                ShowToday = true,
                ShowTodayCircle = true
            };
            var selectedDateLabel = new Label
            {
                AutoSize = true,
                Location = new Point(16, 215),
                Text = calendar.SelectionStart.ToString("yyyy/MM/dd (ddd)", CultureInfo.GetCultureInfo("ja-JP"))
            };
            var todoTextBox = new TextBox
            {
                Location = new Point(16, 240),
                Size = new Size(248, 220),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                AcceptsReturn = true,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                WordWrap = true
            };
            var todoSaveButton = new Button
            {
                Location = new Point(184, 466),
                Size = new Size(80, 28),
                Text = "保存",
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            var todoSaveStatusLabel = new Label
            {
                AutoSize = true,
                Location = new Point(16, 473),
                Text = "未保存の内容があります",
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left
            };
            var todoEntries = new Dictionary<string, string>(dailyTodos, StringComparer.Ordinal);
            var todoDatesWithEntries = todoEntries.Keys
                .Select(key => DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? date : (DateTime?)null)
                .Where(date => date.HasValue)
                .Select(date => date!.Value)
                .ToHashSet();
            var currentTodoDate = calendar.SelectionStart;
            var loadingTodo = false;
            var todoHasUnsavedChanges = false;
            void UpdateTodoDates()
            {
                calendar.RemoveAllBoldedDates();
                calendar.BoldedDates = todoDatesWithEntries.ToArray();
                calendar.UpdateBoldedDates();
            }
            void SaveSelectedTodo()
            {
                if (!todoHasUnsavedChanges)
                {
                    return;
                }

                var dateKey = currentTodoDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                saveDailyTodo(dateKey, todoTextBox.Text);
                if (string.IsNullOrWhiteSpace(todoTextBox.Text))
                {
                    todoEntries.Remove(dateKey);
                    todoDatesWithEntries.Remove(currentTodoDate.Date);
                    todoSaveStatusLabel.Text = "予定を削除しました";
                }
                else
                {
                    todoEntries[dateKey] = todoTextBox.Text;
                    todoDatesWithEntries.Add(currentTodoDate.Date);
                    todoSaveStatusLabel.Text = "予定を保存しました";
                }
                todoHasUnsavedChanges = false;
                UpdateTodoDates();
            }
            void LoadSelectedTodo(DateTime date)
            {
                currentTodoDate = date.Date;
                selectedDateLabel.Text = date.ToString("yyyy/MM/dd (ddd)", CultureInfo.GetCultureInfo("ja-JP"));
                var dateKey = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                loadingTodo = true;
                todoTextBox.Text = todoEntries.TryGetValue(dateKey, out var todo) ? todo : string.Empty;
                loadingTodo = false;
                todoHasUnsavedChanges = false;
                todoSaveStatusLabel.Text = "予定を入力してください。";
            }
            todoTextBox.TextChanged += (_, _) =>
            {
                if (!loadingTodo)
                {
                    todoHasUnsavedChanges = true;
                    todoSaveStatusLabel.Text = "未保存の変更があります";
                }
            };
            calendar.DateChanged += (_, e) =>
            {
                SaveSelectedTodo();
                LoadSelectedTodo(e.Start);
            };
            todoSaveButton.Click += (_, _) => SaveSelectedTodo();
            FormClosing += (_, _) => SaveSelectedTodo();
            UpdateTodoDates();
            LoadSelectedTodo(calendar.SelectionStart);
            todoGroup.Controls.Add(calendar);
            todoGroup.Controls.Add(selectedDateLabel);
            todoGroup.Controls.Add(todoTextBox);
            todoGroup.Controls.Add(todoSaveButton);
            todoGroup.Controls.Add(todoSaveStatusLabel);

            var historyGroup = new GroupBox
            {
                Text = "記録",
                Location = new Point(304, 12),
                Size = new Size(584, 500),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            historyGroup.Controls.Add(new Label
            {
                AutoSize = true,
                Location = new Point(16, 25),
                Text = $"累計作業時間: {FormatTotalWorkTime(totalWorkSeconds)}"
            });
            var historyTabs = new TabControl
            {
                Location = new Point(16, 52),
                Size = new Size(552, 429),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };
            var historyTab = new TabPage("学習記録");
            var growthTab = new TabPage("成長状況");
            var historyGrid = new DataGridView
            {
                Dock = DockStyle.Fill,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                AutoGenerateColumns = false,
                BackgroundColor = SystemColors.Window,
                MultiSelect = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.CellSelect
            };
            historyGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "日付",
                ReadOnly = true,
                Width = 145
            });
            historyGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "作業時間",
                ReadOnly = true,
                Width = 130
            });
            historyGrid.Columns.Add(new DataGridViewTextBoxColumn
            {
                HeaderText = "メモ",
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                ReadOnly = false
            });
            foreach (var entry in dailyWorkHistory
                .Where(entry => entry.Value > 0 && DateOnly.TryParseExact(entry.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                .Select(entry => (Date: DateOnly.ParseExact(entry.Key, "yyyy-MM-dd", CultureInfo.InvariantCulture), entry.Key, entry.Value))
                .OrderByDescending(entry => entry.Date))
            {
                var memo = dailyWorkMemos.TryGetValue(entry.Key, out var savedMemo) ? savedMemo : string.Empty;
                historyGrid.Rows.Add(
                    entry.Date.ToString("yyyy/MM/dd (ddd)", CultureInfo.GetCultureInfo("ja-JP")),
                    FormatTotalWorkTime(entry.Value),
                    memo);
                historyGrid.Rows[historyGrid.Rows.Count - 1].Tag = entry.Key;
            }
            if (historyGrid.Rows.Count == 0)
            {
                var rowIndex = historyGrid.Rows.Add("記録はまだありません", string.Empty, string.Empty);
                historyGrid.Rows[rowIndex].ReadOnly = true;
            }
            historyGrid.CellEndEdit += (_, e) =>
            {
                if (e.RowIndex < 0 || historyGrid.Rows[e.RowIndex].Tag is not string dateKey)
                {
                    return;
                }

                var memo = Convert.ToString(historyGrid.Rows[e.RowIndex].Cells[2].Value) ?? string.Empty;
                saveDailyWorkMemo(dateKey, memo);
            };
            historyTab.Controls.Add(historyGrid);

            const int secondsPerLevel = 30 * 60;
            var totalStudySeconds = Math.Max(0, totalWorkSeconds);
            var completedLevelIntervals = totalStudySeconds / secondsPerLevel;
            var studyLevel = (int)Math.Min(int.MaxValue, completedLevelIntervals + 1);
            var secondsIntoCurrentLevel = (int)(totalStudySeconds % secondsPerLevel);
            var secondsToNextLevel = secondsPerLevel - secondsIntoCurrentLevel;
            var remainingMinutes = secondsToNextLevel / 60;
            var remainingSeconds = secondsToNextLevel % 60;
            var growthLevelLabel = new Label
            {
                AutoSize = true,
                Font = new Font(Font, FontStyle.Bold),
                Location = new Point(24, 28),
                Text = $"学習レベル  Lv.{studyLevel}"
            };
            var growthDescriptionLabel = new Label
            {
                AutoSize = true,
                Location = new Point(24, 68),
                Text = $"累計学習時間: {FormatTotalWorkTime(totalWorkSeconds)}"
            };
            var growthProgressBar = new ProgressBar
            {
                Location = new Point(24, 102),
                Size = new Size(470, 24),
                Maximum = secondsPerLevel,
                Value = secondsIntoCurrentLevel,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            var growthProgressLabel = new Label
            {
                AutoSize = true,
                Location = new Point(24, 136),
                Text = $"次のレベルまであと {remainingMinutes}分 {remainingSeconds}秒"
            };
            var bgmUnlockLabel = new Label
            {
                AutoSize = true,
                Location = new Point(24, 190),
                Text = studyLevel >= 10 ? "Lv.10達成！自作BGMが解放されました。" : $"自作BGMはLv.10で解放（あと{10 - studyLevel}レベル）"
            };
            var bgmLinkLabel = new LinkLabel
            {
                AutoSize = true,
                Location = new Point(24, 216),
                Text = "Lv.10特典：自作BGMを見る・ダウンロード",
                Enabled = studyLevel >= 10
            };
            bgmLinkLabel.LinkClicked += (_, _) => OpenGitHubLink("https://github.com/tomo20260329/BGM-for-StCon3");
            var level20UnlockLabel = new Label
            {
                AutoSize = true,
                Location = new Point(24, 260),
                Text = studyLevel >= 20 ? "Lv.20達成！追加特典が解放されました。" : $"追加特典はLv.20で解放（あと{20 - studyLevel}レベル）"
            };
            var level20LinkLabel = new LinkLabel
            {
                AutoSize = true,
                Location = new Point(24, 286),
                Text = "Lv.20特典を受け取る",
                Enabled = studyLevel >= 20
            };
            level20LinkLabel.LinkClicked += (_, _) => OpenGitHubLink("https://github.com/tomo20260329/StCon3-20");
            growthTab.Controls.Add(growthLevelLabel);
            growthTab.Controls.Add(growthDescriptionLabel);
            growthTab.Controls.Add(growthProgressBar);
            growthTab.Controls.Add(growthProgressLabel);
            growthTab.Controls.Add(bgmUnlockLabel);
            growthTab.Controls.Add(bgmLinkLabel);
            growthTab.Controls.Add(level20UnlockLabel);
            growthTab.Controls.Add(level20LinkLabel);
            historyTabs.TabPages.Add(historyTab);
            historyTabs.TabPages.Add(growthTab);
            historyGroup.Controls.Add(historyTabs);

            var okButton = new Button
            {
                DialogResult = DialogResult.OK,
                Location = new Point(808, 518),
                Size = new Size(80, 30),
                Text = "OK",
                Anchor = AnchorStyles.Bottom | AnchorStyles.Right
            };
            Controls.Add(todoGroup);
            Controls.Add(historyGroup);
            Controls.Add(okButton);
            AcceptButton = okButton;
        }

        private static void OpenGitHubLink(string url)
        {
            try
            {
                Process.Start(new ProcessStartInfo(url)
                {
                    UseShellExecute = true
                });
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                MessageBox.Show($"GitHubリンクを開けませんでした。\\n{ex.Message}", "リンクを開けません", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static string FormatTotalWorkTime(long totalSeconds)
        {
            var hours = totalSeconds / 3600;
            var minutes = totalSeconds % 3600 / 60;
            var seconds = totalSeconds % 60;
            return $"{hours:N0}時間 {minutes:00}分 {seconds:00}秒";
        }
    }
}
