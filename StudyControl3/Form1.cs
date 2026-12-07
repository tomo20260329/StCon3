using System.Globalization;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;

namespace StudyControl3
{
    public partial class Form1 : Form
    {
        private readonly System.Windows.Forms.Timer clockTimer = new();
        private readonly System.Windows.Forms.Timer countdownTimer = new();
        private TimeSpan remaining;
        private TimeSpan workDuration;
        private TimeSpan breakDuration;
        private bool repeatTimer;
        private bool includeBreak;
        private bool workCompletionSoundEnabled;
        private bool breakCompletionSoundEnabled;
        private bool isBreak;
        private Form2? activeSettings;
        private Form2? settingsForm;
        private SoundPlayer? bgmPlayer;
        private string workBgmPath = string.Empty;
        private string breakBgmPath = string.Empty;
        private string? playingBgmPath;
        private string completionSoundPath = string.Empty;
        private bool bgmEnabled;
        private int timerSession;
        private int currentCycle = 1;

        public Form1()
        {
            InitializeComponent();
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
            WindowState = FormWindowState.Maximized;
            clockPanel.Resize += (_, _) => ApplyRoundedCorners(clockPanel);
            countdownPanel.Resize += (_, _) => ApplyRoundedCorners(countdownPanel);
            ApplyRoundedCorners(clockPanel);
            ApplyRoundedCorners(countdownPanel);
            Resize += (_, _) => UpdateResponsiveLayout();
            UpdateClock();
            UpdateResponsiveLayout();
            clockTimer.Interval = 1000;
            clockTimer.Tick += clockTimer_Tick;
            clockTimer.Start();
            countdownTimer.Interval = 1000;
            countdownTimer.Tick += countdownTimer_Tick;
            label3.Text = "00:00:00";
            label4.Text = "停止中";
            settingsForm = new Form2();
            ConnectSettingsForm(settingsForm);
            ApplySettings(settingsForm);
            if (settingsForm.WasTimerRunning)
            {
                ResumeTimer(settingsForm);
            }

            FormClosing += (_, _) =>
            {
                settingsForm?.SaveTimerState(countdownTimer.Enabled, remaining, isBreak, currentCycle);
            };
            FormClosed += (_, _) =>
            {
                clockTimer.Dispose();
                countdownTimer.Dispose();
                StopBgm();
                BackgroundImage?.Dispose();
            };
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (BackgroundImage is null || ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                base.OnPaintBackground(e);
                return;
            }

            e.Graphics.Clear(BackColor);
            var scale = Math.Max(
                (float)ClientSize.Width / BackgroundImage.Width,
                (float)ClientSize.Height / BackgroundImage.Height);
            var width = BackgroundImage.Width * scale;
            var height = BackgroundImage.Height * scale;
            var destination = new RectangleF(
                (ClientSize.Width - width) / 2,
                (ClientSize.Height - height) / 2,
                width,
                height);

            e.Graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            e.Graphics.DrawImage(BackgroundImage, destination);
        }

        private void clockTimer_Tick(object? sender, EventArgs e)
        {
            UpdateClock();
        }

        private void UpdateClock()
        {
            var now = DateTime.Now;
            label1.Text = now.ToString("HH:mm");
            label2.Text = now.ToString("yyyy/MM/dd (dddd)", CultureInfo.GetCultureInfo("ja-JP"));
        }

        private void UpdateResponsiveLayout()
        {
            var contentWidth = Math.Max(0, ClientSize.Width);
            const int margin = 8;
            const int panelGap = 16;
            const int clockPanelHeight = 80;
            const int countdownPanelHeight = 86;
            var clockTop = margin;
            var timerTop = Math.Max(clockTop + clockPanelHeight + panelGap, ClientSize.Height - countdownPanelHeight - 24);
            if (timerTop + countdownPanelHeight > ClientSize.Height - margin)
            {
                timerTop = Math.Max(clockTop + clockPanelHeight + panelGap, ClientSize.Height - countdownPanelHeight - margin);
            }

            SetCenteredPanelBounds(clockPanel, label1, label2, clockTop, clockPanelHeight, contentWidth);
            SetCenteredPanelBounds(countdownPanel, label3, label4, timerTop, countdownPanelHeight, contentWidth);
            button1.SetBounds(Math.Max(0, contentWidth - button1.Width - 12), 12, button1.Width, button1.Height);
            button1.BringToFront();
        }

        private static void SetCenteredPanelBounds(Panel panel, Label firstLabel, Label secondLabel, int top, int height, int availableWidth)
        {
            var firstSize = TextRenderer.MeasureText(firstLabel.Text, firstLabel.Font);
            var secondSize = TextRenderer.MeasureText(secondLabel.Text, secondLabel.Font);
            var width = Math.Min(Math.Max(1, availableWidth - 24), Math.Max(firstSize.Width, secondSize.Width) + 20);
            const int labelGap = 2;
            var labelGroupHeight = firstSize.Height + labelGap + secondSize.Height;
            var labelTop = Math.Max(0, (height - labelGroupHeight) / 2);

            panel.SetBounds((availableWidth - width) / 2, top, width, height);
            firstLabel.SetBounds(0, labelTop, width, firstSize.Height);
            secondLabel.SetBounds(0, labelTop + firstSize.Height + labelGap, width, secondSize.Height);
        }

        private static void ApplyRoundedCorners(Panel panel)
        {
            if (panel.Width <= 0 || panel.Height <= 0)
            {
                return;
            }

            const int cornerRadius = 16;
            var diameter = Math.Min(cornerRadius * 2, Math.Min(panel.Width, panel.Height));
            using var path = new GraphicsPath();
            path.AddArc(0, 0, diameter, diameter, 180, 90);
            path.AddArc(panel.Width - diameter - 1, 0, diameter, diameter, 270, 90);
            path.AddArc(panel.Width - diameter - 1, panel.Height - diameter - 1, diameter, diameter, 0, 90);
            path.AddArc(0, panel.Height - diameter - 1, diameter, diameter, 90, 90);
            path.CloseFigure();

            var previousRegion = panel.Region;
            panel.Region = new Region(path);
            previousRegion?.Dispose();
        }

        private async void countdownTimer_Tick(object? sender, EventArgs e)
        {
            if (remaining > TimeSpan.FromSeconds(1))
            {
                remaining -= TimeSpan.FromSeconds(1);
                UpdateCountdownDisplay();
                activeSettings?.SaveTimerState(true, remaining, isBreak, currentCycle, countWorkSecond: !isBreak);
                return;
            }

            countdownTimer.Stop();
            remaining = TimeSpan.Zero;
            UpdateCountdownDisplay();
            activeSettings?.SaveTimerState(true, remaining, isBreak, currentCycle, countWorkSecond: !isBreak);
            var session = timerSession;
            if (isBreak && breakCompletionSoundEnabled || !isBreak && workCompletionSoundEnabled)
            {
                StopBgm();
                await PlayCompletionSound();
            }

            if (session == timerSession)
            {
                AdvanceTimerSequence();
            }
        }

        private void StartTimer(Form2 settings)
        {
            if (settings.WorkDuration <= TimeSpan.Zero)
            {
                MessageBox.Show("タイマーには1秒以上を設定してください。", "設定エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (settings.IncludeBreak && settings.BreakDuration <= TimeSpan.Zero)
            {
                MessageBox.Show("休憩時間には1秒以上を設定してください。", "設定エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            ApplySettings(settings);
            if (!settings.TimerDisplayEnabled)
            {
                return;
            }

            countdownTimer.Stop();
            timerSession++;
            currentCycle = 1;
            workDuration = settings.WorkDuration;
            breakDuration = settings.BreakDuration;
            repeatTimer = settings.RepeatTimer;
            includeBreak = settings.IncludeBreak;
            workCompletionSoundEnabled = settings.WorkCompletionSoundEnabled;
            breakCompletionSoundEnabled = settings.BreakCompletionSoundEnabled;
            activeSettings = settings;
            BeginWork(settings.WorkDuration);
            settings.SetTimerRunning(true);
            settings.SaveTimerState(true, remaining, isBreak, currentCycle);
        }

        private void ResumeTimer(Form2 settings)
        {
            if (settings.SavedRemaining <= TimeSpan.Zero || !settings.TimerDisplayEnabled)
            {
                settings.SaveTimerState(false, TimeSpan.Zero, false, currentCycle);
                return;
            }

            workDuration = settings.WorkDuration;
            breakDuration = settings.BreakDuration;
            repeatTimer = settings.RepeatTimer;
            includeBreak = settings.IncludeBreak;
            workCompletionSoundEnabled = settings.WorkCompletionSoundEnabled;
            breakCompletionSoundEnabled = settings.BreakCompletionSoundEnabled;
            isBreak = settings.WasBreakPhase;
            currentCycle = settings.SavedCycleNumber;
            remaining = settings.SavedRemaining;
            activeSettings = settings;
            label4.Text = isBreak ? "休憩中" : "作業中";
            SetTimerVisibility(true);
            UpdateCountdownDisplay();
            countdownTimer.Start();
            PlayBgmForPhase(isBreak);
            settings.SetTimerRunning(true);
            settings.SaveTimerState(true, remaining, isBreak, currentCycle);
        }

        private void BeginWork(TimeSpan duration)
        {
            isBreak = false;
            remaining = duration;
            label4.Text = "作業中";
            UpdateCountdownDisplay();
            PlayBgmForPhase(false);
            countdownTimer.Start();
            activeSettings?.SaveTimerState(true, remaining, isBreak, currentCycle);
        }

        private void BeginBreak()
        {
            isBreak = true;
            remaining = breakDuration;
            label4.Text = "休憩中";
            UpdateCountdownDisplay();
            PlayBgmForPhase(true);
            countdownTimer.Start();
            activeSettings?.SaveTimerState(true, remaining, isBreak, currentCycle);
        }

        private void AdvanceTimerSequence()
        {
            if (!isBreak && includeBreak)
            {
                BeginBreak();
            }
            else if (repeatTimer)
            {
                currentCycle++;
                BeginWork(workDuration);
            }
            else
            {
                countdownTimer.Stop();
                label4.Text = "完了";
                UpdateResponsiveLayout();
                PlayBgmForPhase(isBreak);
                activeSettings?.SaveTimerState(false, TimeSpan.Zero, false, currentCycle);
                activeSettings?.SetTimerRunning(false);
                activeSettings = null;
            }
        }

        private void UpdateCountdownDisplay()
        {
            label3.Text = $"{(int)remaining.TotalHours:00}:{remaining.Minutes:00}:{remaining.Seconds:00}";
            UpdateResponsiveLayout();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (settingsForm is null || settingsForm.IsDisposed)
            {
                settingsForm = new Form2();
                ConnectSettingsForm(settingsForm);
            }

            if (!settingsForm.Visible)
            {
                settingsForm.Show();
            }
            settingsForm.Activate();
        }

        private void ConnectSettingsForm(Form2 form2)
        {
            form2.StartRequested += (_, _) => StartTimer(form2);
            form2.StopRequested += (_, _) => StopTimer();
            form2.ResetRequested += (_, _) => ResetTimer();
            form2.ApplyRequested += (_, _) => ApplySettings(form2);
            form2.FormClosing += (_, e) =>
            {
                e.Cancel = true;
                form2.Hide();
            };
        }

        private void ApplySettings(Form2 settings)
        {
            workCompletionSoundEnabled = settings.WorkCompletionSoundEnabled;
            breakCompletionSoundEnabled = settings.BreakCompletionSoundEnabled;
            repeatTimer = settings.RepeatTimer;
            includeBreak = settings.IncludeBreak;
            workDuration = settings.WorkDuration;
            breakDuration = settings.BreakDuration;
            SetTimerVisibility(settings.TimerDisplayEnabled);

            if (!string.IsNullOrWhiteSpace(settings.BackgroundImagePath))
            {
                ApplyBackgroundImage(settings.BackgroundImagePath);
            }
            else
            {
                var previousBackground = BackgroundImage;
                BackgroundImage = null;
                previousBackground?.Dispose();
                Invalidate();
            }
            workBgmPath = settings.WorkBgmPath;
            breakBgmPath = settings.BreakBgmPath;
            ApplyBgmSettings(settings.BgmEnabled);
            ConfigureCompletionSound(settings.CompletionSoundPath);
        }

        private void ConfigureCompletionSound(string path)
        {
            if (!string.IsNullOrWhiteSpace(path) && !File.Exists(path))
            {
                MessageBox.Show($"終了音ファイルが見つかりません。\\n{path}", "終了音設定エラー", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(path))
                {
                    using var player = new SoundPlayer(path);
                    player.Load();
                }
                completionSoundPath = path;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show($"終了音を読み込めませんでした。WAVファイルを確認してください。\\n{ex.Message}", "終了音設定エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async Task PlayCompletionSound()
        {
            if (string.IsNullOrWhiteSpace(completionSoundPath))
            {
                SystemSounds.Beep.Play();
                await Task.Delay(300);
                return;
            }

            var path = completionSoundPath;
            try
            {
                using var player = new SoundPlayer(path);
                await Task.Run(player.PlaySync);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
            {
                MessageBox.Show($"終了音を再生できませんでした。\\n{ex.Message}", "再生エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyBackgroundImage(string path)
        {
            try
            {
                using var source = Image.FromFile(path);
                var newBackground = new Bitmap(source);
                var oldBackground = BackgroundImage;
                BackgroundImage = newBackground;
                BackgroundImageLayout = ImageLayout.None;
                Invalidate();
                oldBackground?.Dispose();
            }
            catch (Exception ex) when (ex is IOException or ArgumentException or OutOfMemoryException or ExternalException)
            {
                MessageBox.Show($"背景画像を読み込めませんでした。\n{ex.Message}", "読み込みエラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyBgmSettings(bool enabled)
        {
            bgmEnabled = enabled;
            if (!bgmEnabled || !countdownTimer.Enabled)
            {
                StopBgm();
                return;
            }

            PlayBgmForPhase(isBreak);
        }

        private void PlayBgmForPhase(bool breakPhase)
        {
            if (!bgmEnabled)
            {
                StopBgm();
                return;
            }

            var path = breakPhase ? breakBgmPath : workBgmPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                StopBgm();
                return;
            }

            if (!File.Exists(path))
            {
                StopBgm();
                MessageBox.Show($"BGMファイルが見つかりません。\n{path}", "BGM設定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.Equals(playingBgmPath, path, StringComparison.OrdinalIgnoreCase) && bgmPlayer is not null)
            {
                return;
            }

            StopBgm();
            var player = new SoundPlayer(path);
            try
            {
                player.Load();
                player.PlayLooping();
                bgmPlayer = player;
                playingBgmPath = path;
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException)
            {
                player.Dispose();
                MessageBox.Show($"BGMを再生できませんでした。WAVファイルを確認してください。\n{ex.Message}", "再生エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopBgm()
        {
            if (bgmPlayer is not null)
            {
                bgmPlayer.Stop();
                bgmPlayer.Dispose();
                bgmPlayer = null;
            }
            playingBgmPath = null;
        }

        private void ResetTimer()
        {
            StopTimer();
            remaining = TimeSpan.Zero;
            label3.Text = "00:00:00";
            label4.Text = "停止中";
        }

        private void StopTimer()
        {
            timerSession++;
            countdownTimer.Stop();
            StopBgm();
            label4.Text = "停止中";
            UpdateResponsiveLayout();
            activeSettings?.SaveTimerState(false, remaining, isBreak, currentCycle);
            activeSettings?.SetTimerRunning(false);
            activeSettings = null;
        }

        private void SetTimerVisibility(bool isVisible)
        {
            label3.Visible = isVisible;
            label4.Visible = isVisible;
            if (!isVisible)
            {
                StopTimer();
            }
        }
    }
}
