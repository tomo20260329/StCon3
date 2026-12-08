using System.Globalization;
using System.Drawing.Drawing2D;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using NAudio.Wave;

namespace StudyControl3
{
    public partial class Form1 : Form
    {
        private readonly System.Windows.Forms.Timer clockTimer = new();
        private readonly System.Windows.Forms.Timer countdownTimer = new();
        private readonly System.Windows.Forms.Timer windowRainAnimationTimer = new() { Interval = 33 };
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
        private WaveOutEvent? bgmPlayer;
        private AudioFileReader? bgmReader;
        private readonly LoopingAudioPlayer ambientSoundPlayer = new();
        private string ambientSoundPath = string.Empty;
        private bool ambientSoundEnabled;
        private volatile bool bgmLoopEnabled;
        private int bgmPlaybackGeneration;
        private string workBgmPath = string.Empty;
        private string breakBgmPath = string.Empty;
        private string? playingBgmPath;
        private string completionSoundPath = string.Empty;
        private bool bgmEnabled;
        private int timerSession;
        private int currentCycle = 1;
        private string backgroundTheme = string.Empty;
        private int backgroundTimeSlot = -1;
        private int backgroundMonth = -1;
        private int windowRainAnimationFrame;
        private DateTime? windowSnowStartedAtUtc;

        public Form1()
        {
            InitializeComponent();
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();
            ambientSoundPlayer.PlaybackFailed += exception =>
            {
                if (!IsDisposed && IsHandleCreated)
                {
                    BeginInvoke(() => MessageBox.Show(
                        $"環境音を再生できませんでした。MP3またはWAVファイルを確認してください。\\n{exception.Message}",
                        "環境音再生エラー",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error));
                }
            };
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
            windowRainAnimationTimer.Tick += (_, _) =>
            {
                windowRainAnimationFrame = (windowRainAnimationFrame + 1) % 10000;
                Invalidate();
            };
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
                windowRainAnimationTimer.Dispose();
                StopBgm();
                StopAmbientSound();
                ambientSoundPlayer.Dispose();
                BackgroundImage?.Dispose();
            };
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (ClientSize.Width <= 0 || ClientSize.Height <= 0)
            {
                base.OnPaintBackground(e);
                return;
            }

            if (BackgroundImage is not null)
            {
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
                return;
            }

            if (IsTimeBasedTheme(backgroundTheme))
            {
                DrawTimeBasedBackground(e.Graphics, backgroundTheme, DateTime.Now.Hour / 3);
                return;
            }

            if (backgroundTheme.StartsWith("クラシック:", StringComparison.Ordinal))
            {
                DrawModernBackground(e.Graphics);
                return;
            }

            base.OnPaintBackground(e);
        }

        private static bool IsTimeBasedTheme(string theme) =>
            theme.StartsWith("窓:", StringComparison.Ordinal);

        private void DrawTimeBasedBackground(Graphics graphics, string theme, int timeSlot)
        {
            var bounds = ClientRectangle;
            var categoryAndChoice = theme.Split(':', 2);
            if (bounds.Width <= 0 || bounds.Height <= 0 || categoryAndChoice.Length != 2)
            {
                return;
            }

            var weather = categoryAndChoice[1];
            var palette = timeSlot switch
            {
                0 => (Top: Color.FromArgb(27, 38, 58), Bottom: Color.FromArgb(54, 68, 87)),
                1 => (Top: Color.FromArgb(39, 52, 70), Bottom: Color.FromArgb(76, 91, 106)),
                2 => (Top: Color.FromArgb(113, 139, 158), Bottom: Color.FromArgb(166, 184, 190)),
                3 => (Top: Color.FromArgb(106, 165, 195), Bottom: Color.FromArgb(190, 211, 205)),
                4 => (Top: Color.FromArgb(91, 155, 190), Bottom: Color.FromArgb(170, 200, 190)),
                5 => (Top: Color.FromArgb(92, 146, 177), Bottom: Color.FromArgb(165, 186, 183)),
                6 => (Top: Color.FromArgb(83, 116, 145), Bottom: Color.FromArgb(137, 158, 168)),
                _ => (Top: Color.FromArgb(31, 43, 61), Bottom: Color.FromArgb(59, 73, 89))
            };

            if (weather is "曇り" or "雨" or "雪")
            {
                var gray = weather == "雪" ? Color.FromArgb(185, 198, 207) : Color.FromArgb(112, 128, 141);
                palette = (BlendColor(palette.Top, gray, 0.56f), BlendColor(palette.Bottom, gray, 0.38f));
            }

            using (var gradient = new LinearGradientBrush(bounds, palette.Top, palette.Bottom, LinearGradientMode.Vertical))
            {
                graphics.FillRectangle(gradient, bounds);
            }

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            DrawViewHorizon(graphics, bounds, timeSlot, DateTime.Now.Month);
            if (weather == "雪" && windowSnowStartedAtUtc.HasValue)
            {
                var snowElapsed = DateTime.UtcNow - windowSnowStartedAtUtc.Value;
                if (snowElapsed >= TimeSpan.FromMinutes(30))
                {
                    DrawAccumulatedSnow(graphics, bounds, snowElapsed);
                }
            }

            if (weather == "晴れ" && timeSlot is < 2 or > 5)
            {
                DrawMoonAndStars(graphics, bounds);
            }
            DrawWindowWeather(graphics, bounds, weather, windowRainAnimationFrame);
            DrawGlassSurface(graphics, bounds);
            if (weather == "雨")
            {
                DrawRainOnGlass(graphics, bounds, windowRainAnimationFrame);
            }
            else if (weather == "雪")
            {
                DrawSnowOnGlass(graphics, bounds, windowRainAnimationFrame);
            }
            DrawWindowOuterFrame(graphics, bounds);
        }

        private static void DrawAccumulatedSnow(Graphics graphics, Rectangle bounds, TimeSpan elapsed)
        {
            var minutes = Math.Clamp(elapsed.TotalMinutes, 30, 60);
            var depthRatio = 0.08f + 0.14f * (float)(minutes - 30) / 30;
            var depth = bounds.Height * depthRatio;
            var baseHeight = bounds.Height * 0.94f;
            using var snowPath = new GraphicsPath();
            snowPath.StartFigure();
            snowPath.AddBezier(
                0, baseHeight - depth * 0.72f,
                bounds.Width * 0.25f, baseHeight - depth * 1.35f,
                bounds.Width * 0.68f, baseHeight - depth * 0.92f,
                bounds.Width, baseHeight - depth * 0.78f);
            snowPath.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            snowPath.CloseFigure();
            using var snowBrush = new SolidBrush(Color.FromArgb(238, 235, 243, 247));
            using var snowEdgePen = new Pen(Color.FromArgb(170, 255, 255, 255), Math.Max(1f, bounds.Width / 1500f));
            graphics.FillPath(snowBrush, snowPath);
            graphics.DrawBezier(
                snowEdgePen,
                0, baseHeight - depth * 0.72f,
                bounds.Width * 0.25f, baseHeight - depth * 1.35f,
                bounds.Width * 0.68f, baseHeight - depth * 0.92f,
                bounds.Width, baseHeight - depth * 0.78f);
        }

        private static void DrawAnimatedNatureScene(Graphics graphics, Rectangle bounds, string scene, int frame)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            switch (scene)
            {
                case "葉が揺れる木":
                    DrawSwayingTree(graphics, bounds, frame);
                    break;
                case "焚き火":
                    DrawAnimatedCampfire(graphics, bounds, frame);
                    break;
                case "波":
                    DrawAnimatedWaves(graphics, bounds);
                    break;
            }
        }

        private static void DrawSwayingTree(Graphics graphics, Rectangle bounds, int frame)
        {
            using var sky = new LinearGradientBrush(bounds, Color.FromArgb(255, 57, 133, 190), Color.FromArgb(255, 196, 218, 172), LinearGradientMode.Vertical);
            graphics.FillRectangle(sky, bounds);
            var random = new Random(7741);
            var sway = (float)Math.Sin(frame * 0.035f) * bounds.Width * 0.012f;

            using (var distantCanopy = new SolidBrush(Color.FromArgb(255, 25, 68, 40)))
            {
                graphics.FillEllipse(distantCanopy, -bounds.Width * 0.22f, -bounds.Height * 0.44f, bounds.Width * 0.76f, bounds.Height * 0.9f);
                graphics.FillEllipse(distantCanopy, bounds.Width * 0.20f, -bounds.Height * 0.52f, bounds.Width * 0.88f, bounds.Height * 0.92f);
                graphics.FillEllipse(distantCanopy, bounds.Width * 0.72f, -bounds.Height * 0.40f, bounds.Width * 0.60f, bounds.Height * 0.86f);
            }

            using var distantTrunkBrush = new SolidBrush(Color.FromArgb(255, 48, 58, 39));
            for (var i = 0; i < 14; i++)
            {
                var x = i * bounds.Width / 13f + random.Next(-bounds.Width / 45, bounds.Width / 45 + 1);
                var width = bounds.Width * (0.009f + random.NextSingle() * 0.014f);
                var top = bounds.Height * (0.03f + random.NextSingle() * 0.18f);
                graphics.FillPolygon(distantTrunkBrush, new[]
                {
                    new PointF(x - width * 0.25f, top), new PointF(x + width * 0.25f, top),
                    new PointF(x + width * 1.2f, bounds.Height * 0.87f), new PointF(x - width * 1.1f, bounds.Height * 0.87f)
                });
            }

            using (var forestFloor = new GraphicsPath())
            using (var forestFloorBrush = new LinearGradientBrush(
                new Rectangle(0, (int)(bounds.Height * 0.83f), bounds.Width, Math.Max(1, (int)(bounds.Height * 0.17f))),
                Color.FromArgb(255, 69, 103, 53), Color.FromArgb(255, 34, 65, 38), LinearGradientMode.Vertical))
            {
                forestFloor.AddBezier(0, bounds.Height * 0.85f, bounds.Width * 0.27f, bounds.Height * 0.80f, bounds.Width * 0.68f, bounds.Height * 0.91f, bounds.Width, bounds.Height * 0.83f);
                forestFloor.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
                forestFloor.CloseFigure();
                graphics.FillPath(forestFloorBrush, forestFloor);
            }

            using var darkLeafBrush = new SolidBrush(Color.FromArgb(255, 25, 78, 35));
            using var greenLeafBrush = new SolidBrush(Color.FromArgb(255, 42, 105, 42));
            using var midLeafBrush = new SolidBrush(Color.FromArgb(255, 66, 131, 47));
            using var lightLeafBrush = new SolidBrush(Color.FromArgb(255, 98, 151, 55));
            using var yellowLeafBrush = new SolidBrush(Color.FromArgb(255, 157, 177, 69));
            var leafBrushes = new[] { darkLeafBrush, greenLeafBrush, midLeafBrush, lightLeafBrush, yellowLeafBrush };
            for (var i = 0; i < 360; i++)
            {
                var x = random.Next(bounds.Width);
                var y = random.Next((int)(bounds.Height * 0.72f));
                var size = 0.45f + random.NextSingle() * 0.9f;
                var leafWidth = bounds.Width * 0.009f * size;
                var leafHeight = bounds.Height * 0.014f * size;
                var movement = (float)Math.Sin(frame * 0.035f + i * 0.61f) * bounds.Width * 0.004f;
                graphics.FillEllipse(leafBrushes[random.Next(leafBrushes.Length)], x + movement, y, leafWidth, leafHeight);
            }

            using var bark = new LinearGradientBrush(
                new RectangleF(-bounds.Width * 0.10f, 0, bounds.Width * 0.28f, bounds.Height),
                Color.FromArgb(255, 29, 34, 29), Color.FromArgb(255, 90, 76, 48), LinearGradientMode.Horizontal);
            using var trunkEdge = new Pen(Color.FromArgb(120, 20, 25, 20), Math.Max(2, bounds.Width / 500f));
            using var trunkPath = new GraphicsPath();
            trunkPath.AddBezier(-bounds.Width * 0.22f, bounds.Height * 1.08f, -bounds.Width * 0.13f, bounds.Height * 0.72f, bounds.Width * 0.02f, bounds.Height * 0.30f, bounds.Width * 0.25f + sway, -bounds.Height * 0.08f);
            trunkPath.AddBezier(bounds.Width * 0.37f + sway, -bounds.Height * 0.08f, bounds.Width * 0.20f, bounds.Height * 0.36f, bounds.Width * 0.06f, bounds.Height * 0.78f, bounds.Width * 0.08f, bounds.Height * 1.08f);
            trunkPath.CloseFigure();
            graphics.FillPath(bark, trunkPath);
            graphics.DrawPath(trunkEdge, trunkPath);

            using var branchPen = new Pen(Color.FromArgb(255, 39, 43, 30), Math.Max(10, bounds.Width / 90f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawBezier(branchPen, bounds.Width * 0.11f, bounds.Height * 0.50f, bounds.Width * 0.30f, bounds.Height * 0.44f, bounds.Width * 0.39f + sway, bounds.Height * 0.27f, bounds.Width * 0.62f + sway, bounds.Height * 0.12f);
            graphics.DrawBezier(branchPen, bounds.Width * 0.15f, bounds.Height * 0.36f, bounds.Width * 0.34f, bounds.Height * 0.31f, bounds.Width * 0.44f + sway, bounds.Height * 0.16f, bounds.Width * 0.52f + sway, -bounds.Height * 0.02f);

            using var rightTrunk = new SolidBrush(Color.FromArgb(255, 34, 50, 34));
            var rightTreeX = bounds.Width * 0.91f;
            graphics.FillPolygon(rightTrunk, new[]
            {
                new PointF(rightTreeX - bounds.Width * 0.12f, bounds.Height * 1.05f),
                new PointF(rightTreeX + bounds.Width * 0.08f, bounds.Height * 1.05f),
                new PointF(rightTreeX + bounds.Width * 0.02f, -bounds.Height * 0.06f),
                new PointF(rightTreeX - bounds.Width * 0.12f, -bounds.Height * 0.06f)
            });
            graphics.DrawBezier(branchPen, rightTreeX - bounds.Width * 0.07f, bounds.Height * 0.55f, bounds.Width * 0.77f, bounds.Height * 0.39f, bounds.Width * 0.61f - sway, bounds.Height * 0.23f, bounds.Width * 0.48f - sway, bounds.Height * 0.12f);

            using var sunlight = new SolidBrush(Color.FromArgb(35, 255, 249, 194));
            graphics.FillEllipse(sunlight, bounds.Width * 0.43f, bounds.Height * 0.16f, bounds.Width * 0.07f, bounds.Height * 0.12f);
            }

            private static void DrawAnimatedCampfire(Graphics graphics, Rectangle bounds, int frame)
        {
            using var night = new SolidBrush(Color.FromArgb(255, 3, 4, 5));
            graphics.FillRectangle(night, bounds);
            var centerX = bounds.Width * 0.5f;
            var baseY = bounds.Height * 0.91f;
            var fireScale = Math.Min(bounds.Width, bounds.Height);
            var flicker = (float)Math.Sin(frame * 0.31f) * fireScale * 0.045f;
            using var glow = new SolidBrush(Color.FromArgb(52, 255, 76, 12));
            using var outerFlame = new SolidBrush(Color.FromArgb(255, 210, 48, 10));
            using var goldFlame = new SolidBrush(Color.FromArgb(255, 255, 112, 13));
            using var innerFlame = new SolidBrush(Color.FromArgb(255, 255, 211, 76));
            graphics.FillEllipse(glow, centerX - fireScale * 0.42f, baseY - fireScale * 0.62f, fireScale * 0.84f, fireScale * 0.67f);

            using var emberBed = new SolidBrush(Color.FromArgb(255, 37, 22, 16));
            graphics.FillEllipse(emberBed, centerX - fireScale * 0.38f, baseY - fireScale * 0.09f, fireScale * 0.76f, fireScale * 0.13f);
            var random = new Random(1901);
            for (var i = 0; i < 12; i++)
            {
                var offset = (random.NextSingle() - 0.5f) * fireScale * 0.52f;
                var height = fireScale * (0.18f + random.NextSingle() * 0.28f);
                var lean = (float)Math.Sin(frame * 0.17f + i * 1.4f) * fireScale * 0.04f;
                var width = fireScale * (0.075f + random.NextSingle() * 0.07f);
                using var flameBrush = new SolidBrush(i % 3 == 0 ? Color.FromArgb(255, 255, 189, 43) : i % 2 == 0 ? Color.FromArgb(255, 244, 93, 16) : Color.FromArgb(255, 205, 43, 9));
                using var flame = new GraphicsPath();
                flame.AddBezier(centerX + offset - width / 2, baseY, centerX + offset - width * 0.85f, baseY - height * 0.32f, centerX + offset + lean - width * 0.18f, baseY - height * 0.75f, centerX + offset + lean, baseY - height);
                flame.AddBezier(centerX + offset + lean, baseY - height, centerX + offset + lean + width * 0.45f, baseY - height * 0.70f, centerX + offset + width * 0.72f, baseY - height * 0.30f, centerX + offset + width / 2, baseY);
                flame.CloseFigure();
                graphics.FillPath(flameBrush, flame);
            }

            using var coreFlame = new SolidBrush(Color.FromArgb(255, 255, 219, 97));
            graphics.FillEllipse(coreFlame, centerX - fireScale * 0.08f, baseY - fireScale * 0.23f - flicker * 0.2f, fireScale * 0.16f, fireScale * 0.24f);
            using var logPen = new Pen(Color.FromArgb(255, 60, 34, 23), Math.Max(12, fireScale / 22f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            using var logHighlight = new Pen(Color.FromArgb(255, 111, 58, 29), Math.Max(3, fireScale / 100f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            graphics.DrawLine(logPen, centerX - fireScale * 0.38f, baseY - fireScale * 0.04f, centerX + fireScale * 0.35f, baseY - fireScale * 0.15f);
            graphics.DrawLine(logPen, centerX - fireScale * 0.30f, baseY - fireScale * 0.16f, centerX + fireScale * 0.37f, baseY - fireScale * 0.03f);
            graphics.DrawLine(logHighlight, centerX - fireScale * 0.28f, baseY - fireScale * 0.06f, centerX + fireScale * 0.18f, baseY - fireScale * 0.13f);
            using var emberBrush = new SolidBrush(Color.FromArgb(220, 255, 122, 22));
            for (var i = 0; i < 8; i++)
            {
                var rise = (frame * (1 + i % 3) + i * 97) % Math.Max(1, (int)(fireScale * 0.55f));
                var x = centerX + (float)Math.Sin(frame * 0.05f + i * 2.1f) * fireScale * 0.17f;
                graphics.FillEllipse(emberBrush, x, baseY - fireScale * 0.3f - rise, Math.Max(2, fireScale / 180f), Math.Max(2, fireScale / 180f));
            }
        }

        private static void DrawAnimatedWaves(Graphics graphics, Rectangle bounds)
        {
            using var sky = new LinearGradientBrush(bounds, Color.FromArgb(255, 113, 183, 221), Color.FromArgb(255, 214, 225, 203), LinearGradientMode.Vertical);
            using var seaBrush = new LinearGradientBrush(bounds, Color.FromArgb(255, 27, 133, 190), Color.FromArgb(255, 16, 94, 139), LinearGradientMode.Vertical);
            graphics.FillRectangle(sky, bounds);
            graphics.FillRectangle(seaBrush, 0, bounds.Height * 0.31f, bounds.Width, bounds.Height * 0.69f);

            using var headland = new GraphicsPath();
            headland.AddPolygon(new[]
            {
                new PointF(bounds.Width * 0.57f, bounds.Height * 0.38f),
                new PointF(bounds.Width * 0.66f, bounds.Height * 0.18f),
                new PointF(bounds.Width * 0.77f, bounds.Height * 0.06f),
                new PointF(bounds.Width * 0.91f, bounds.Height * 0.05f),
                new PointF(bounds.Width, bounds.Height * 0.12f),
                new PointF(bounds.Width, bounds.Height * 0.55f),
                new PointF(bounds.Width * 0.77f, bounds.Height * 0.49f),
                new PointF(bounds.Width * 0.65f, bounds.Height * 0.43f)
            });
            using var mountainBrush = new SolidBrush(Color.FromArgb(255, 42, 102, 137));
            graphics.FillPath(mountainBrush, headland);

            using var shore = new GraphicsPath();
            shore.AddBezier(bounds.Width * 0.80f, bounds.Height * 0.43f, bounds.Width * 0.76f, bounds.Height * 0.57f, bounds.Width * 0.68f, bounds.Height * 0.76f, bounds.Width * 0.58f, bounds.Height);
            shore.AddLine(bounds.Width, bounds.Height, bounds.Width, bounds.Height * 0.43f);
            shore.AddBezier(bounds.Width, bounds.Height * 0.43f, bounds.Width * 0.91f, bounds.Height * 0.41f, bounds.Width * 0.85f, bounds.Height * 0.42f, bounds.Width * 0.80f, bounds.Height * 0.43f);
            shore.CloseFigure();
            using var sandBrush = new SolidBrush(Color.FromArgb(255, 210, 205, 173));
            graphics.FillPath(sandBrush, shore);

            using var coastalGreen = new SolidBrush(Color.FromArgb(255, 53, 103, 56));
            var vegetation = new GraphicsPath();
            vegetation.AddBezier(bounds.Width * 0.80f, bounds.Height * 0.56f, bounds.Width * 0.88f, bounds.Height * 0.49f, bounds.Width * 0.93f, bounds.Height * 0.54f, bounds.Width, bounds.Height * 0.46f);
            vegetation.AddLine(bounds.Width, bounds.Height, bounds.Width * 0.70f, bounds.Height);
            vegetation.CloseFigure();
            graphics.FillPath(coastalGreen, vegetation);

            var seaClip = graphics.Save();
            using var seaArea = new GraphicsPath();
            seaArea.AddLine(0, bounds.Height * 0.30f, 0, bounds.Height);
            seaArea.AddLine(0, bounds.Height, bounds.Width * 0.58f, bounds.Height);
            seaArea.AddBezier(bounds.Width * 0.58f, bounds.Height, bounds.Width * 0.68f, bounds.Height * 0.76f,
                bounds.Width * 0.76f, bounds.Height * 0.57f, bounds.Width * 0.80f, bounds.Height * 0.43f);
            seaArea.AddLine(bounds.Width * 0.80f, bounds.Height * 0.43f, 0, bounds.Height * 0.30f);
            seaArea.CloseFigure();
            graphics.SetClip(seaArea);
            using var foamPen = new Pen(Color.FromArgb(170, 235, 247, 242), Math.Max(2, bounds.Width / 500f)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
            for (var row = 0; row < 3; row++)
            {
                var y = bounds.Height * (0.54f + row * 0.12f);
                var startX = bounds.Width * (0.10f + row * 0.08f);
                var endX = bounds.Width * (0.44f + row * 0.08f);
                using var wave = new GraphicsPath();
                wave.AddBezier(startX, y + bounds.Height * 0.012f, bounds.Width * 0.24f, y - bounds.Height * 0.012f,
                    bounds.Width * 0.34f, y + bounds.Height * 0.018f, endX, y);
                graphics.DrawPath(foamPen, wave);
            }

            graphics.Restore(seaClip);
        }

        private static Color BlendColor(Color first, Color second, float amount) => Color.FromArgb(
            (int)(first.R + (second.R - first.R) * amount),
            (int)(first.G + (second.G - first.G) * amount),
            (int)(first.B + (second.B - first.B) * amount));

        private static void DrawViewHorizon(Graphics graphics, Rectangle bounds, int timeSlot, int month)
        {
            var treeColor = timeSlot is 0 or 1 or 7
                ? Color.FromArgb(225, 35, 52, 54)
                : Color.FromArgb(220, 66, 111, 81);
            using var distantHillBrush = new SolidBrush(Color.FromArgb(210, 115, 145, 145));
            using var nearHillBrush = new SolidBrush(treeColor);
            using var distantHill = new GraphicsPath();
            distantHill.AddBezier(0, bounds.Height * 0.63f, bounds.Width * 0.22f, bounds.Height * 0.43f, bounds.Width * 0.48f, bounds.Height * 0.69f, bounds.Width * 0.72f, bounds.Height * 0.51f);
            distantHill.AddBezier(bounds.Width * 0.72f, bounds.Height * 0.51f, bounds.Width * 0.86f, bounds.Height * 0.43f, bounds.Width * 0.93f, bounds.Height * 0.53f, bounds.Width, bounds.Height * 0.48f);
            distantHill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            distantHill.CloseFigure();
            graphics.FillPath(distantHillBrush, distantHill);

            using var nearHill = new GraphicsPath();
            nearHill.AddBezier(0, bounds.Height * 0.78f, bounds.Width * 0.28f, bounds.Height * 0.6f, bounds.Width * 0.56f, bounds.Height * 0.82f, bounds.Width, bounds.Height * 0.65f);
            nearHill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            nearHill.CloseFigure();
            graphics.FillPath(nearHillBrush, nearHill);

            DrawSeasonalTrees(graphics, bounds, timeSlot, month);
        }

        private static void DrawSeasonalTrees(Graphics graphics, Rectangle bounds, int timeSlot, int month)
        {
            var isNight = timeSlot is 0 or 1 or 7;
            var season = month switch
            {
                >= 3 and <= 5 => "春",
                >= 6 and <= 8 => "夏",
                >= 9 and <= 11 => "秋",
                _ => "冬"
            };
            using var trunkBrush = new SolidBrush(isNight ? Color.FromArgb(235, 39, 43, 39) : Color.FromArgb(235, 91, 67, 48));
            var treePositions = new[] { bounds.Width * 0.12f, bounds.Width * 0.28f, bounds.Width * 0.76f, bounds.Width * 0.91f };
            foreach (var x in treePositions)
            {
                var baseY = bounds.Height * (x < bounds.Width * 0.3f ? 0.66f : 0.63f);
                var size = bounds.Height * (x < bounds.Width * 0.3f ? 0.16f : 0.13f);
                var trunkWidth = size * 0.12f;
                graphics.FillPolygon(trunkBrush, new[]
                {
                    new PointF(x - trunkWidth / 2, baseY),
                    new PointF(x + trunkWidth / 2, baseY),
                    new PointF(x + trunkWidth * 0.28f, baseY - size * 0.68f),
                    new PointF(x - trunkWidth * 0.28f, baseY - size * 0.68f)
                });

                if (season == "冬")
                {
                    using var evergreenBrush = new SolidBrush(isNight ? Color.FromArgb(240, 24, 43, 42) : Color.FromArgb(240, 31, 82, 59));
                    for (var layer = 0; layer < 3; layer++)
                    {
                        var top = baseY - size * (0.48f + layer * 0.22f);
                        var halfWidth = size * (0.35f - layer * 0.085f);
                        graphics.FillPolygon(evergreenBrush, new[]
                        {
                            new PointF(x, top - size * 0.32f),
                            new PointF(x + halfWidth, top + size * 0.15f),
                            new PointF(x + halfWidth * 0.62f, top + size * 0.11f),
                            new PointF(x, top + size * 0.28f),
                            new PointF(x - halfWidth * 0.62f, top + size * 0.11f),
                            new PointF(x - halfWidth, top + size * 0.15f)
                        });
                    }

                    continue;
                }

                var foliageColor = season switch
                {
                    "春" => isNight ? Color.FromArgb(230, 131, 79, 91) : Color.FromArgb(235, 238, 164, 183),
                    "秋" => isNight ? Color.FromArgb(235, 130, 61, 31) : Color.FromArgb(240, 204, 91, 35),
                    _ => isNight ? Color.FromArgb(235, 30, 65, 43) : Color.FromArgb(240, 54, 112, 59)
                };
                using var foliageBrush = new SolidBrush(foliageColor);
                var crown = new RectangleF(x - size * 0.48f, baseY - size * 1.12f, size * 0.96f, size * 0.78f);
                graphics.FillEllipse(foliageBrush, crown);
                graphics.FillEllipse(foliageBrush, crown.X + crown.Width * 0.10f, crown.Y + crown.Height * 0.19f, crown.Width * 0.56f, crown.Height * 0.66f);
                graphics.FillEllipse(foliageBrush, crown.X + crown.Width * 0.40f, crown.Y + crown.Height * 0.12f, crown.Width * 0.52f, crown.Height * 0.70f);

                if (season == "春")
                {
                    using var blossomBrush = new SolidBrush(Color.FromArgb(225, 255, 218, 228));
                    for (var petal = 0; petal < 5; petal++)
                    {
                        var angle = petal * Math.PI * 2 / 5;
                        var blossomX = x + (float)Math.Cos(angle) * size * 0.25f;
                        var blossomY = baseY - size * 0.82f + (float)Math.Sin(angle) * size * 0.19f;
                        graphics.FillEllipse(blossomBrush, blossomX, blossomY, Math.Max(2, size * 0.11f), Math.Max(2, size * 0.1f));
                    }
                }
                else if (season == "秋")
                {
                    using var mapleBrush = new SolidBrush(Color.FromArgb(235, 242, 151, 51));
                    for (var leaf = 0; leaf < 4; leaf++)
                    {
                        var leafX = crown.X + crown.Width * (0.12f + leaf * 0.21f);
                        var leafY = crown.Y + crown.Height * (leaf % 2 == 0 ? 0.18f : 0.52f);
                        var leafWidth = crown.Width * 0.22f;
                        var leafHeight = crown.Height * 0.30f;
                        graphics.FillPolygon(mapleBrush, new[]
                        {
                            new PointF(leafX + leafWidth * 0.50f, leafY),
                            new PointF(leafX + leafWidth * 0.66f, leafY + leafHeight * 0.27f),
                            new PointF(leafX + leafWidth, leafY + leafHeight * 0.12f),
                            new PointF(leafX + leafWidth * 0.79f, leafY + leafHeight * 0.48f),
                            new PointF(leafX + leafWidth * 0.95f, leafY + leafHeight * 0.60f),
                            new PointF(leafX + leafWidth * 0.64f, leafY + leafHeight * 0.72f),
                            new PointF(leafX + leafWidth * 0.74f, leafY + leafHeight),
                            new PointF(leafX + leafWidth * 0.50f, leafY + leafHeight * 0.82f),
                            new PointF(leafX + leafWidth * 0.26f, leafY + leafHeight),
                            new PointF(leafX + leafWidth * 0.36f, leafY + leafHeight * 0.72f),
                            new PointF(leafX + leafWidth * 0.05f, leafY + leafHeight * 0.60f),
                            new PointF(leafX + leafWidth * 0.21f, leafY + leafHeight * 0.48f),
                            new PointF(leafX, leafY + leafHeight * 0.12f),
                            new PointF(leafX + leafWidth * 0.34f, leafY + leafHeight * 0.27f)
                        });
                    }
                }
            }
        }

        private static void DrawWindowWeather(Graphics graphics, Rectangle bounds, string weather, int animationFrame)
        {
            switch (weather)
            {
                case "曇り":
                    using (var cloudBrush = new SolidBrush(Color.FromArgb(175, 225, 231, 230)))
                    {
                        DrawCloud(graphics, cloudBrush, bounds.Width / 5, bounds.Height / 5, 1.45f);
                        DrawCloud(graphics, cloudBrush, bounds.Width * 3 / 5, bounds.Height / 3, 1.15f);
                    }
                    break;
                case "雨":
                    using (var cloudBrush = new SolidBrush(Color.FromArgb(195, 91, 107, 120)))
                    using (var rainPen = new Pen(Color.FromArgb(145, 211, 226, 235), Math.Max(1.5f, bounds.Width / 900f)))
                    {
                        DrawCloud(graphics, cloudBrush, bounds.Width / 5, bounds.Height / 5, 1.4f);
                        DrawCloud(graphics, cloudBrush, bounds.Width * 3 / 5, bounds.Height / 4, 1.2f);
                        var random = new Random(41);
                        var rainLeft = bounds.Width / 12;
                        var rainRight = Math.Max(rainLeft + 1, bounds.Width * 11 / 12);
                        var rainWidth = rainRight - rainLeft;
                        var rainHeight = Math.Max(1, bounds.Height);
                        for (var i = 0; i < 115; i++)
                        {
                            var startX = random.Next(rainLeft, rainRight);
                            var startY = random.Next(rainHeight);
                            var speed = random.Next(10, 18);
                            var diagonalSpeed = Math.Max(1, speed / 3);
                            var xOffset = (animationFrame * diagonalSpeed) % rainWidth;
                            var x = rainLeft + (startX - rainLeft - xOffset + rainWidth) % rainWidth;
                            var y = (startY + animationFrame * speed) % rainHeight;
                            graphics.DrawLine(rainPen, x, y, x - Math.Max(3, bounds.Width / 220f), y + Math.Max(8, bounds.Height / 32f));
                        }
                    }
                    break;
                case "雪":
                    using (var cloudBrush = new SolidBrush(Color.FromArgb(205, 235, 240, 242)))
                    using (var snowBrush = new SolidBrush(Color.FromArgb(220, 255, 255, 255)))
                    {
                        DrawCloud(graphics, cloudBrush, bounds.Width / 5, bounds.Height / 5, 1.4f);
                        DrawCloud(graphics, cloudBrush, bounds.Width * 3 / 5, bounds.Height / 4, 1.2f);
                        var random = new Random(53);
                        var snowWidth = Math.Max(1, bounds.Width * 5 / 6);
                        var snowHeight = Math.Max(1, bounds.Height);
                        for (var i = 0; i < 100; i++)
                        {
                            var startX = random.Next(snowWidth);
                            var startY = random.Next(snowHeight);
                            var speed = random.Next(3, 8);
                            var drift = random.Next(1, 4);
                            var x = bounds.Width / 12 + (startX + animationFrame * drift) % snowWidth;
                            var y = (startY + animationFrame * speed) % snowHeight;
                            var size = random.Next(3, 8);
                            graphics.FillEllipse(snowBrush, x, y, size, size);
                        }
                    }
                    break;
            }
        }

        private static void DrawMoonAndStars(Graphics graphics, Rectangle bounds)
        {
            var x = bounds.Width * 0.78f;
            var y = bounds.Height * 0.17f;
            var moonSize = Math.Max(38, bounds.Height / 12f);
            using var crescentPath = new GraphicsPath();
            crescentPath.AddBezier(
                x + moonSize * 0.54f, y,
                x + moonSize * 1.08f, y + moonSize * 0.12f,
                x + moonSize * 1.08f, y + moonSize * 0.88f,
                x + moonSize * 0.54f, y + moonSize);
            crescentPath.AddBezier(
                x + moonSize * 0.54f, y + moonSize,
                x + moonSize * 0.82f, y + moonSize * 0.73f,
                x + moonSize * 0.82f, y + moonSize * 0.27f,
                x + moonSize * 0.54f, y);
            crescentPath.CloseFigure();
            using var moonBrush = new SolidBrush(Color.FromArgb(245, 239, 235, 205));
            graphics.FillPath(moonBrush, crescentPath);
            using var moonShadePen = new Pen(Color.FromArgb(100, 177, 183, 166), Math.Max(1f, moonSize / 24f));
            graphics.DrawArc(moonShadePen, x + moonSize * 0.66f, y + moonSize * 0.16f, moonSize * 0.29f, moonSize * 0.68f, -72, 144);
            using var starBrush = new SolidBrush(Color.FromArgb(180, 246, 242, 222));
            foreach (var point in new[]
            {
                new PointF(bounds.Width * 0.18f, bounds.Height * 0.19f),
                new PointF(bounds.Width * 0.38f, bounds.Height * 0.31f),
                new PointF(bounds.Width * 0.58f, bounds.Height * 0.13f),
                new PointF(bounds.Width * 0.67f, bounds.Height * 0.39f)
            })
            {
                graphics.FillEllipse(starBrush, point.X, point.Y, 4, 4);
            }
        }

        private static void DrawGlassSurface(Graphics graphics, Rectangle bounds)
        {
            var state = graphics.Save();
            graphics.SetClip(bounds);
            using var tintBrush = new SolidBrush(Color.FromArgb(6, 205, 225, 235));
            graphics.FillRectangle(tintBrush, bounds);
            graphics.Restore(state);
        }

        private static void DrawRainOnGlass(Graphics graphics, Rectangle bounds, int animationFrame)
        {
            var state = graphics.Save();
            using var clip = new Region(bounds);
            graphics.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Intersect);
            using var dropBrush = new SolidBrush(Color.FromArgb(72, 218, 237, 247));
            using var highlightPen = new Pen(Color.FromArgb(155, 236, 248, 255), Math.Max(1f, bounds.Width / 1600f));
            using var shadowPen = new Pen(Color.FromArgb(70, 53, 87, 105), Math.Max(1f, bounds.Width / 1300f));

            var random = new Random(1207);
            var travelHeight = Math.Max(1, bounds.Height);
            var minX = Math.Max(12, bounds.Width / 40);
            var maxX = Math.Max(minX + 1, bounds.Width - minX);
            for (var i = 0; i < 34; i++)
            {
                var x = random.Next(minX, maxX);
                var startY = random.Next(travelHeight);
                var speed = random.Next(1, 5);
                var y = (startY + animationFrame * speed) % travelHeight;
                var size = random.Next(5, 12) * Math.Max(0.7f, bounds.Width / 1200f);
                var drop = new RectangleF(x, y, size, size * 1.8f);
                graphics.FillEllipse(dropBrush, drop);
                graphics.DrawArc(highlightPen, drop.X + size * 0.17f, drop.Y + size * 0.2f, size * 0.58f, size * 0.75f, 205, 115);
                graphics.DrawArc(shadowPen, drop.X + size * 0.4f, drop.Y + size * 0.55f, size * 0.48f, size, 10, 125);
                if (i % 5 == 0)
                {
                    using var trailPen = new Pen(Color.FromArgb(42, 218, 237, 247), Math.Max(1f, size * 0.22f));
                    graphics.DrawLine(trailPen, x + size / 2, y + size * 1.6f, x + size / 2 - 1, y + size * 3.2f);
                }
            }

            graphics.Restore(state);
        }

        private static void DrawSnowOnGlass(Graphics graphics, Rectangle bounds, int animationFrame)
        {
            const int fadeDurationFrames = 152;
            const int cycleDurationFrames = 303;
            var age = animationFrame % cycleDurationFrames;
            if (age >= fadeDurationFrames)
            {
                return;
            }

            var random = new Random(863 + animationFrame / cycleDurationFrames);
            var x = random.Next(Math.Max(1, bounds.Width));
            var y = random.Next(Math.Max(1, bounds.Height));
            var opacity = (int)(210 * (1f - (float)age / fadeDurationFrames));
            using var snowBrush = new SolidBrush(Color.FromArgb(opacity, 255, 255, 255));
            var size = random.Next(4, 10) * Math.Max(0.7f, bounds.Width / 1200f);
            var state = graphics.Save();
            graphics.SetClip(bounds);
            graphics.FillEllipse(snowBrush, x, y, size, size);
            graphics.FillEllipse(snowBrush, x - size * 0.55f, y + size * 0.35f, size * 0.8f, size * 0.8f);
            graphics.FillEllipse(snowBrush, x + size * 0.45f, y + size * 0.35f, size * 0.8f, size * 0.8f);
            graphics.Restore(state);
        }

        private static void DrawWindowOuterFrame(Graphics graphics, Rectangle bounds)
        {
            var frame = Math.Max(10, Math.Min(bounds.Width, bounds.Height) / 55);
            var bevel = Math.Max(2, frame / 7);
            var top = new Rectangle(0, 0, bounds.Width, frame);
            var bottom = new Rectangle(0, bounds.Height - frame, bounds.Width, frame);
            var left = new Rectangle(0, frame, frame, Math.Max(1, bounds.Height - frame * 2));
            var right = new Rectangle(bounds.Width - frame, frame, frame, Math.Max(1, bounds.Height - frame * 2));
            using var topBrush = new LinearGradientBrush(top, Color.FromArgb(255, 78, 80, 82), Color.FromArgb(255, 20, 21, 22), LinearGradientMode.Vertical);
            using var bottomBrush = new LinearGradientBrush(bottom, Color.FromArgb(255, 8, 9, 10), Color.FromArgb(255, 47, 49, 51), LinearGradientMode.Vertical);
            using var leftBrush = new LinearGradientBrush(left, Color.FromArgb(255, 66, 68, 70), Color.FromArgb(255, 14, 15, 16), LinearGradientMode.Horizontal);
            using var rightBrush = new LinearGradientBrush(right, Color.FromArgb(255, 8, 9, 10), Color.FromArgb(255, 43, 45, 47), LinearGradientMode.Horizontal);
            using var innerHighlightPen = new Pen(Color.FromArgb(170, 174, 181, 185), Math.Max(1, bevel / 3));
            using var innerShadowPen = new Pen(Color.FromArgb(210, 5, 6, 7), Math.Max(1, bevel / 2));
            graphics.FillRectangle(topBrush, top);
            graphics.FillRectangle(bottomBrush, bottom);
            graphics.FillRectangle(leftBrush, left);
            graphics.FillRectangle(rightBrush, right);
            graphics.FillRectangle(Brushes.Black, frame, frame, bounds.Width - frame * 2, bevel);
            graphics.FillRectangle(Brushes.Black, frame, bounds.Height - frame - bevel, bounds.Width - frame * 2, bevel);
            graphics.DrawLine(innerHighlightPen, frame, frame, bounds.Width - frame, frame);
            graphics.DrawLine(innerHighlightPen, frame, frame, frame, bounds.Height - frame);
            graphics.DrawLine(innerShadowPen, frame, bounds.Height - frame, bounds.Width - frame, bounds.Height - frame);
            graphics.DrawLine(innerShadowPen, bounds.Width - frame, frame, bounds.Width - frame, bounds.Height - frame);
        }

        private static void DrawNatureScene(Graphics graphics, Rectangle bounds, string season, int timeSlot)
        {
            var ground = season switch
            {
                "春" => Color.FromArgb(130, 178, 126),
                "夏" => Color.FromArgb(71, 145, 94),
                "秋" => Color.FromArgb(175, 125, 75),
                _ => Color.FromArgb(181, 207, 220)
            };
            using var hillBrush = new SolidBrush(Color.FromArgb(180, ground));
            using var hill = new GraphicsPath();
            hill.AddBezier(0, bounds.Height * 0.68f, bounds.Width * 0.28f, bounds.Height * 0.46f, bounds.Width * 0.63f, bounds.Height * 0.82f, bounds.Width, bounds.Height * 0.59f);
            hill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            hill.CloseFigure();
            graphics.FillPath(hillBrush, hill);

            if (season == "春")
            {
                DrawBlossomBranches(graphics, bounds.Width, bounds.Height);
            }
            else if (season == "夏")
            {
                DrawMeadow(graphics, bounds.Width, bounds.Height);
            }
            else if (season == "秋")
            {
                DrawAutumnLeaves(graphics, bounds.Width, bounds.Height);
            }
            else
            {
                DrawSnow(graphics, bounds.Width, bounds.Height);
            }

            if (timeSlot is 0 or 1 or 7)
            {
                using var shade = new SolidBrush(Color.FromArgb(48, 10, 20, 42));
                graphics.FillRectangle(shade, bounds);
            }
        }

        private static void DrawTownScene(Graphics graphics, Rectangle bounds, string townType, int timeSlot)
        {
            var night = timeSlot is 0 or 1 or 7;
            var horizon = (int)(bounds.Height * 0.72f);
            var random = new Random(townType == "都会" ? 313 : 317);
            if (townType == "都会")
            {
                using var distantBrush = new SolidBrush(night ? Color.FromArgb(170, 43, 59, 80) : Color.FromArgb(145, 111, 143, 158));
                using var buildingBrush = new SolidBrush(night ? Color.FromArgb(235, 24, 35, 53) : Color.FromArgb(225, 75, 99, 119));
                using var cityWindowBrush = new SolidBrush(Color.FromArgb(220, 255, 218, 147));
                var x = -18;
                while (x < bounds.Width)
                {
                    var width = random.Next(70, 145);
                    var height = random.Next(Math.Max(85, bounds.Height / 3), Math.Max(100, bounds.Height * 3 / 4));
                    var top = horizon - height;
                    graphics.FillRectangle(distantBrush, x, top - 48, width, height + 48);
                    graphics.FillRectangle(buildingBrush, x + 8, top, width - 16, height);
                    graphics.FillRectangle(buildingBrush, x + width / 2 - 13, top - 12, 26, 14);
                    for (var windowY = top + 18; windowY < horizon - 14; windowY += 27)
                    {
                        for (var windowX = x + 19; windowX < x + width - 18; windowX += 24)
                        {
                            if (night && random.Next(100) < 64)
                            {
                                graphics.FillRectangle(cityWindowBrush, windowX, windowY, 8, 11);
                            }
                            else if (!night && random.Next(100) < 24)
                            {
                                using var reflectionBrush = new SolidBrush(Color.FromArgb(65, 235, 220, 167));
                                graphics.FillRectangle(reflectionBrush, windowX, windowY, 8, 11);
                            }
                        }
                    }
                    x += width - 5;
                }

                using var cityRoadBrush = new SolidBrush(Color.FromArgb(230, 47, 54, 61));
                graphics.FillPolygon(cityRoadBrush, new[] { new PointF(bounds.Width * 0.43f, horizon), new PointF(bounds.Width * 0.57f, horizon), new PointF(bounds.Width * 0.82f, bounds.Height), new PointF(bounds.Width * 0.18f, bounds.Height) });
                using var lanePen = new Pen(Color.FromArgb(170, 232, 208, 132), Math.Max(2, bounds.Width / 400f));
                graphics.DrawLine(lanePen, bounds.Width / 2, horizon + 16, bounds.Width / 2, bounds.Height);
                using var sidewalkBrush = new SolidBrush(Color.FromArgb(225, 112, 119, 119));
                graphics.FillRectangle(sidewalkBrush, 0, horizon, bounds.Width, Math.Max(3, bounds.Height / 100));
                return;
            }

            using var farHillBrush = new SolidBrush(night ? Color.FromArgb(160, 49, 73, 72) : Color.FromArgb(150, 112, 159, 119));
            using var nearHillBrush = new SolidBrush(night ? Color.FromArgb(235, 35, 66, 54) : Color.FromArgb(235, 77, 139, 77));
            using var farHill = new GraphicsPath();
            farHill.AddBezier(0, bounds.Height * 0.61f, bounds.Width * 0.25f, bounds.Height * 0.36f, bounds.Width * 0.62f, bounds.Height * 0.62f, bounds.Width, bounds.Height * 0.43f);
            farHill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            farHill.CloseFigure();
            graphics.FillPath(farHillBrush, farHill);
            using var nearHill = new GraphicsPath();
            nearHill.AddBezier(0, bounds.Height * 0.78f, bounds.Width * 0.28f, bounds.Height * 0.55f, bounds.Width * 0.68f, bounds.Height * 0.91f, bounds.Width, bounds.Height * 0.67f);
            nearHill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
            nearHill.CloseFigure();
            graphics.FillPath(nearHillBrush, nearHill);

            using var fieldPen = new Pen(Color.FromArgb(90, 215, 207, 135), Math.Max(2, bounds.Width / 450f));
            for (var row = 0; row < 7; row++)
            {
                var y = bounds.Height * (0.72f + row * 0.045f);
                graphics.DrawBezier(fieldPen, 0, y, bounds.Width * 0.3f, y - 25, bounds.Width * 0.7f, y + 20, bounds.Width, y - 8);
            }

            using var roadBrush = new SolidBrush(Color.FromArgb(230, 171, 151, 115));
            using var road = new GraphicsPath();
            road.AddBezier(bounds.Width * 0.38f, bounds.Height, bounds.Width * 0.48f, bounds.Height * 0.81f, bounds.Width * 0.31f, bounds.Height * 0.75f, bounds.Width * 0.48f, bounds.Height * 0.62f);
            road.AddLine(bounds.Width * 0.53f, bounds.Height * 0.62f, bounds.Width * 0.41f, bounds.Height);
            road.CloseFigure();
            graphics.FillPath(roadBrush, road);

            using var houseBrush = new SolidBrush(night ? Color.FromArgb(235, 61, 69, 62) : Color.FromArgb(240, 218, 194, 151));
            using var roofBrush = new SolidBrush(Color.FromArgb(240, 112, 75, 62));
            using var windowBrush = new SolidBrush(Color.FromArgb(235, 255, 218, 140));
            var housePoints = new[]
            {
                new PointF(bounds.Width * 0.14f, bounds.Height * 0.59f),
                new PointF(bounds.Width * 0.80f, bounds.Height * 0.54f),
                new PointF(bounds.Width * 0.70f, bounds.Height * 0.68f)
            };
            foreach (var point in housePoints)
            {
                var scale = point.Y / bounds.Height;
                var houseWidth = bounds.Width * (0.11f + 0.03f * scale);
                var houseHeight = bounds.Height * (0.12f + 0.03f * scale);
                var houseX = point.X;
                var houseY = point.Y;
                graphics.FillPolygon(roofBrush, new[]
                {
                    new PointF(houseX - 8, houseY),
                    new PointF(houseX + houseWidth * 0.5f, houseY - houseHeight * 0.52f),
                    new PointF(houseX + houseWidth + 8, houseY)
                });
                graphics.FillRectangle(houseBrush, houseX, houseY, houseWidth, houseHeight);
                graphics.FillRectangle(windowBrush, houseX + houseWidth * 0.65f, houseY + houseHeight * 0.24f, houseWidth * 0.14f, houseHeight * 0.24f);
                graphics.FillRectangle(roofBrush, houseX + houseWidth * 0.2f, houseY + houseHeight * 0.48f, houseWidth * 0.18f, houseHeight * 0.52f);
            }

            using var treeBrush = new SolidBrush(night ? Color.FromArgb(235, 27, 56, 48) : Color.FromArgb(235, 45, 105, 63));
            using var trunkBrush = new SolidBrush(Color.FromArgb(235, 91, 71, 52));
            foreach (var treeX in new[] { bounds.Width * 0.07f, bounds.Width * 0.92f, bounds.Width * 0.61f })
            {
                var treeY = bounds.Height * (treeX > bounds.Width * 0.8f ? 0.62f : 0.69f);
                graphics.FillRectangle(trunkBrush, treeX - 5, treeY + 22, 10, 42);
                graphics.FillEllipse(treeBrush, treeX - 27, treeY - 12, 54, 48);
                graphics.FillEllipse(treeBrush, treeX - 19, treeY - 29, 40, 43);
            }
        }

        private static void DrawWeatherScene(Graphics graphics, Rectangle bounds, string weather)
        {
            switch (weather)
            {
                case "曇り":
                    DrawClouds(graphics, bounds.Width, bounds.Height);
                    break;
                case "雨":
                    DrawRain(graphics, bounds.Width, bounds.Height);
                    break;
                case "雪":
                    DrawClouds(graphics, bounds.Width, bounds.Height);
                    DrawSnow(graphics, bounds.Width, bounds.Height);
                    break;
                default:
                    using (var hillBrush = new SolidBrush(Color.FromArgb(110, 108, 169, 118)))
                    using (var hill = new GraphicsPath())
                    {
                        hill.AddBezier(0, bounds.Height * 0.78f, bounds.Width * 0.24f, bounds.Height * 0.57f, bounds.Width * 0.58f, bounds.Height * 0.87f, bounds.Width, bounds.Height * 0.66f);
                        hill.AddLine(bounds.Width, bounds.Height, 0, bounds.Height);
                        hill.CloseFigure();
                        graphics.FillPath(hillBrush, hill);
                    }
                    break;
            }
        }

        private void DrawModernBackground(Graphics graphics)
        {
            var bounds = ClientRectangle;
            var topColor = BackColor;
            var bottomColor = backgroundTheme switch
            {
                "クラシック: 花" => Color.FromArgb(232, 215, 187),
                "クラシック: 草原" => Color.FromArgb(235, 215, 157),
                "クラシック: 雨" => Color.FromArgb(102, 137, 159),
                "クラシック: 雲" => Color.FromArgb(236, 241, 238),
                "クラシック: 雪" => Color.FromArgb(177, 205, 221),
                "クラシック: 桜" => Color.FromArgb(246, 232, 236),
                "クラシック: 紅葉" => Color.FromArgb(220, 199, 171),
                "クラシック: 金木犀" => Color.FromArgb(248, 239, 216),
                "クラシック: コスモス" => Color.FromArgb(239, 230, 243),
                "クラシック: 森林" => Color.FromArgb(16, 43, 39),
                "クラシック: 夜空" => Color.FromArgb(48, 65, 98),
                "クラシック: 夜景" => Color.FromArgb(43, 58, 83),
                _ => BackColor
            };
            using (var gradient = new LinearGradientBrush(bounds, topColor, bottomColor, LinearGradientMode.Vertical))
            {
                graphics.FillRectangle(gradient, bounds);
            }

            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (backgroundTheme == "クラシック: 花")
            {
                DrawFlower(graphics, 80, 145, 0.9f, Color.FromArgb(75, 186, 128, 119));
                DrawFlower(graphics, bounds.Width - 95, bounds.Height - 115, 1.15f, Color.FromArgb(65, 173, 125, 113));
                DrawFlower(graphics, bounds.Width - 145, 105, 0.55f, Color.FromArgb(55, 199, 157, 125));
            }
            else if (backgroundTheme == "クラシック: 草原")
            {
                DrawMeadow(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 森林")
            {
                DrawPineForest(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 夜空")
            {
                DrawNightSky(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 雨")
            {
                DrawRain(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 雲")
            {
                DrawClouds(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 雪")
            {
                DrawSnow(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 桜")
            {
                DrawBlossomBranches(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 紅葉")
            {
                DrawAutumnLeaves(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 金木犀")
            {
                DrawOsmanthus(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: コスモス")
            {
                DrawCosmos(graphics, bounds.Width, bounds.Height);
            }
            else if (backgroundTheme == "クラシック: 夜景")
            {
                DrawCityNight(graphics, bounds.Width, bounds.Height);
            }
        }

        private static void DrawRain(Graphics graphics, int width, int height)
        {
            using var cloudBrush = new SolidBrush(Color.FromArgb(95, 48, 69, 86));
            DrawCloud(graphics, cloudBrush, 105, 115, 1.15f);
            DrawCloud(graphics, cloudBrush, width - 135, 205, 0.9f);
            using var rainPen = new Pen(Color.FromArgb(65, 224, 239, 244), 2);
            var random = new Random(41);
            for (var i = 0; i < 95; i++)
            {
                var x = random.Next(0, Math.Max(1, width));
                var y = random.Next(90, Math.Max(91, height));
                graphics.DrawLine(rainPen, x, y, x - 8, y + 22);
            }
        }

        private static void DrawClouds(Graphics graphics, int width, int height)
        {
            using var cloudBrush = new SolidBrush(Color.FromArgb(115, 255, 255, 248));
            using var distantBrush = new SolidBrush(Color.FromArgb(70, 235, 248, 250));
            DrawCloud(graphics, distantBrush, 105, 145, 1.35f);
            DrawCloud(graphics, cloudBrush, width - 155, 110, 1.05f);
            DrawCloud(graphics, distantBrush, width / 2 + 65, height - 90, 0.82f);
        }

        private static void DrawCloud(Graphics graphics, Brush brush, int x, int y, float scale)
        {
            graphics.FillEllipse(brush, x, y + 18 * scale, 94 * scale, 35 * scale);
            graphics.FillEllipse(brush, x + 17 * scale, y, 42 * scale, 46 * scale);
            graphics.FillEllipse(brush, x + 43 * scale, y + 7 * scale, 50 * scale, 42 * scale);
            graphics.FillEllipse(brush, x + 63 * scale, y + 20 * scale, 34 * scale, 30 * scale);
        }

        private static void DrawSnow(Graphics graphics, int width, int height)
        {
            using var snowBrush = new SolidBrush(Color.FromArgb(155, 255, 255, 255));
            using var flakePen = new Pen(Color.FromArgb(100, 255, 255, 255), 1.5f);
            var random = new Random(53);
            for (var i = 0; i < 75; i++)
            {
                var x = random.Next(8, Math.Max(9, width - 8));
                var y = random.Next(8, Math.Max(9, height - 8));
                var radius = random.Next(2, 6);
                if (radius < 4)
                {
                    graphics.FillEllipse(snowBrush, x, y, radius, radius);
                    continue;
                }

                graphics.DrawLine(flakePen, x - radius, y, x + radius, y);
                graphics.DrawLine(flakePen, x, y - radius, x, y + radius);
                graphics.DrawLine(flakePen, x - radius * 0.7f, y - radius * 0.7f, x + radius * 0.7f, y + radius * 0.7f);
                graphics.DrawLine(flakePen, x - radius * 0.7f, y + radius * 0.7f, x + radius * 0.7f, y - radius * 0.7f);
            }
        }

        private static void DrawBlossomBranches(Graphics graphics, int width, int height)
        {
            using var petalBrush = new SolidBrush(Color.FromArgb(145, 255, 190, 207));
            using var lightPetalBrush = new SolidBrush(Color.FromArgb(125, 255, 214, 224));
            using var petalEdgePen = new Pen(Color.FromArgb(95, 226, 151, 174), 1);
            var random = new Random(61);
            for (var i = 0; i < 34; i++)
            {
                var x = random.Next(20, Math.Max(21, width - 20));
                var y = random.Next(25, Math.Max(26, height - 25));
                var size = random.Next(7, 15);
                DrawSakuraPetal(graphics, i % 3 == 0 ? lightPetalBrush : petalBrush, petalEdgePen, x, y, size, random.Next(-80, 81));
            }
        }

        private static void DrawSakuraPetal(Graphics graphics, Brush brush, Pen outline, int x, int y, int size, int angle)
        {
            var state = graphics.Save();
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform(angle);
            using var petal = new GraphicsPath();
            petal.AddBezier(0, 0, -size * 0.8f, -size * 0.35f, -size * 0.45f, -size, 0, -size);
            petal.AddBezier(0, -size, size * 0.45f, -size, size * 0.8f, -size * 0.35f, 0, 0);
            graphics.FillPath(brush, petal);
            graphics.DrawPath(outline, petal);
            graphics.Restore(state);
        }

        private static void DrawAutumnLeaves(Graphics graphics, int width, int height)
        {
            using var amberBrush = new SolidBrush(Color.FromArgb(90, 197, 139, 75));
            using var goldBrush = new SolidBrush(Color.FromArgb(82, 218, 178, 98));
            using var russetBrush = new SolidBrush(Color.FromArgb(75, 181, 112, 82));
            var random = new Random(67);
            for (var i = 0; i < 23; i++)
            {
                var x = random.Next(18, Math.Max(19, width - 18));
                var y = random.Next(18, Math.Max(19, height - 18));
                var size = random.Next(12, 24);
                var brush = i % 3 == 0 ? russetBrush : i % 2 == 0 ? goldBrush : amberBrush;
                DrawMapleLeaf(graphics, brush, x, y, size, random.Next(-70, 71));
            }
        }

        private static void DrawMapleLeaf(Graphics graphics, Brush brush, int x, int y, int size, int angle)
        {
            var state = graphics.Save();
            graphics.TranslateTransform(x, y);
            graphics.RotateTransform(angle);
            var points = new[]
            {
                new PointF(0, -size), new PointF(size * 0.18f, -size * 0.48f),
                new PointF(size * 0.55f, -size * 0.68f), new PointF(size * 0.45f, -size * 0.28f),
                new PointF(size, -size * 0.35f), new PointF(size * 0.6f, size * 0.02f),
                new PointF(size * 0.73f, size * 0.42f), new PointF(size * 0.2f, size * 0.25f),
                new PointF(0, size * 0.95f), new PointF(-size * 0.2f, size * 0.25f),
                new PointF(-size * 0.73f, size * 0.42f), new PointF(-size * 0.6f, size * 0.02f),
                new PointF(-size, -size * 0.35f), new PointF(-size * 0.45f, -size * 0.28f),
                new PointF(-size * 0.55f, -size * 0.68f), new PointF(-size * 0.18f, -size * 0.48f)
            };
            graphics.FillPolygon(brush, points);
            using var veinPen = new Pen(Color.FromArgb(100, 139, 107, 67), Math.Max(1f, size / 13f));
            graphics.DrawLine(veinPen, 0, size * 0.72f, 0, -size * 0.76f);
            graphics.Restore(state);
        }

        private static void DrawOsmanthus(Graphics graphics, int width, int height)
        {
            using var branchPen = new Pen(Color.FromArgb(55, 102, 111, 77), 2);
            using var leafBrush = new SolidBrush(Color.FromArgb(48, 91, 126, 91));
            using var flowerBrush = new SolidBrush(Color.FromArgb(95, 231, 177, 82));
            graphics.DrawBezier(branchPen, 0, height - 80, width * 0.28f, height - 160, width * 0.66f, height - 50, width, height - 170);
            var random = new Random(79);
            for (var i = 0; i < 18; i++)
            {
                var x = random.Next(15, Math.Max(16, width - 15));
                var y = random.Next(30, Math.Max(31, height - 35));
                var leafState = graphics.Save();
                graphics.TranslateTransform(x, y);
                graphics.RotateTransform(random.Next(-45, 46));
                graphics.FillEllipse(leafBrush, -20, -7, 40, 14);
                graphics.Restore(leafState);
                for (var j = 0; j < 4; j++)
                {
                    var offsetX = random.Next(-7, 8);
                    var offsetY = random.Next(-7, 8);
                    graphics.FillEllipse(flowerBrush, x + offsetX, y + offsetY, 5, 5);
                }
            }
        }

        private static void DrawCosmos(Graphics graphics, int width, int height)
        {
            using var stemPen = new Pen(Color.FromArgb(95, 92, 130, 92), 2);
            var flowers = new (int X, int Height, float Scale, Color Color)[]
            {
                ((int)(width * 0.055f), 125, 0.56f, Color.FromArgb(150, 195, 115, 166)),
                ((int)(width * 0.13f), 185, 0.72f, Color.FromArgb(145, 226, 146, 174)),
                ((int)(width * 0.22f), 105, 0.48f, Color.FromArgb(145, 166, 137, 193)),
                ((int)(width * 0.79f), 115, 0.5f, Color.FromArgb(145, 215, 132, 169)),
                ((int)(width * 0.87f), 195, 0.76f, Color.FromArgb(150, 188, 120, 177)),
                ((int)(width * 0.95f), 145, 0.62f, Color.FromArgb(145, 226, 153, 175)),
                ((int)(width * 0.34f), 78, 0.38f, Color.FromArgb(115, 192, 135, 184)),
                ((int)(width * 0.68f), 82, 0.4f, Color.FromArgb(115, 190, 136, 185))
            };
            foreach (var flower in flowers)
            {
                var stemTop = height - flower.Height;
                graphics.DrawBezier(stemPen, flower.X, height, flower.X - 8, stemTop + 35, flower.X + 11, stemTop + 16, flower.X, stemTop);
                DrawCosmosFlower(graphics, flower.X, stemTop, flower.Scale, flower.Color);
            }
        }

        private static void DrawCosmosFlower(Graphics graphics, int centerX, int centerY, float scale, Color color)
        {
            using var petalBrush = new SolidBrush(color);
            using var centerBrush = new SolidBrush(Color.FromArgb(175, 244, 202, 92));
            const int petalCount = 8;
            for (var i = 0; i < petalCount; i++)
            {
                var state = graphics.Save();
                graphics.TranslateTransform(centerX, centerY);
                graphics.RotateTransform(i * 360f / petalCount);
                graphics.FillEllipse(petalBrush, -5 * scale, -22 * scale, 10 * scale, 20 * scale);
                graphics.Restore(state);
            }
            graphics.FillEllipse(centerBrush, centerX - 5 * scale, centerY - 5 * scale, 10 * scale, 10 * scale);
        }

        private static void DrawFlower(Graphics graphics, int centerX, int centerY, float scale, Color color)
        {
            using var petalBrush = new SolidBrush(color);
            using var centerBrush = new SolidBrush(Color.FromArgb(Math.Min(130, color.A + 40), 214, 169, 91));
            const int petalCount = 6;
            for (var i = 0; i < petalCount; i++)
            {
                var state = graphics.Save();
                graphics.TranslateTransform(centerX, centerY);
                graphics.RotateTransform(i * 360f / petalCount);
                graphics.FillEllipse(petalBrush, -10 * scale, -35 * scale, 20 * scale, 34 * scale);
                graphics.Restore(state);
            }
            graphics.FillEllipse(centerBrush, centerX - 7 * scale, centerY - 7 * scale, 14 * scale, 14 * scale);
        }

        private static void DrawMeadow(Graphics graphics, int width, int height)
        {
            using var sunBrush = new SolidBrush(Color.FromArgb(145, 255, 227, 155));
            graphics.FillEllipse(sunBrush, width - 190, 75, 74, 74);

            using var farHillBrush = new SolidBrush(Color.FromArgb(95, 160, 186, 128));
            using var nearHillBrush = new SolidBrush(Color.FromArgb(125, 139, 169, 105));
            using var meadowBrush = new SolidBrush(Color.FromArgb(165, 121, 155, 91));
            using var farHill = new GraphicsPath();
            farHill.AddBezier(0, height * 0.70f, width * 0.26f, height * 0.53f, width * 0.54f, height * 0.72f, width, height * 0.56f);
            farHill.AddLine(width, height, 0, height);
            farHill.CloseFigure();
            graphics.FillPath(farHillBrush, farHill);

            using var nearHill = new GraphicsPath();
            nearHill.AddBezier(0, height * 0.80f, width * 0.25f, height * 0.65f, width * 0.62f, height * 0.87f, width, height * 0.68f);
            nearHill.AddLine(width, height, 0, height);
            nearHill.CloseFigure();
            graphics.FillPath(nearHillBrush, nearHill);

            using var meadow = new GraphicsPath();
            meadow.AddBezier(0, height * 0.88f, width * 0.30f, height * 0.76f, width * 0.65f, height * 0.93f, width, height * 0.79f);
            meadow.AddLine(width, height, 0, height);
            meadow.CloseFigure();
            graphics.FillPath(meadowBrush, meadow);

            DrawFlower(graphics, 72, height - 58, 0.38f, Color.FromArgb(150, 255, 238, 191));
            DrawFlower(graphics, width - 85, height - 74, 0.48f, Color.FromArgb(145, 255, 226, 173));
            DrawFlower(graphics, width / 2 - 125, height - 28, 0.28f, Color.FromArgb(130, 255, 242, 205));
        }

        private static void DrawPineForest(Graphics graphics, int width, int height)
        {
            using var distantBrush = new SolidBrush(Color.FromArgb(65, 9, 32, 31));
            using var forestBrush = new SolidBrush(Color.FromArgb(95, 8, 39, 36));
            using var nearBrush = new SolidBrush(Color.FromArgb(115, 9, 34, 33));
            var random = new Random(17);
            for (var x = -30; x < width + 60; x += 95)
            {
                var treeHeight = 110 + random.Next(35, 115);
                DrawPine(graphics, distantBrush, x, height - 12, treeHeight, 48);
                DrawPine(graphics, forestBrush, x + 42, height - 4, treeHeight * 0.76f, 42);
                if (x % 2 == 0)
                {
                    DrawPine(graphics, nearBrush, x + 20, 12, treeHeight * 0.54f, 34);
                }
            }
        }

        private static void DrawPine(Graphics graphics, Brush brush, int x, int baseY, float treeHeight, float treeWidth)
        {
            var topY = baseY - treeHeight;
            var points = new[]
            {
                new PointF(x, topY),
                new PointF(x - treeWidth / 2, baseY - treeHeight * 0.32f),
                new PointF(x - treeWidth * 0.22f, baseY - treeHeight * 0.32f),
                new PointF(x - treeWidth * 0.68f, baseY - treeHeight * 0.02f),
                new PointF(x + treeWidth * 0.68f, baseY - treeHeight * 0.02f),
                new PointF(x + treeWidth * 0.22f, baseY - treeHeight * 0.32f),
                new PointF(x + treeWidth / 2, baseY - treeHeight * 0.32f)
            };
            graphics.FillPolygon(brush, points);
        }

        private static void DrawNightSky(Graphics graphics, int width, int height)
        {
            using var starBrush = new SolidBrush(Color.FromArgb(125, 245, 227, 174));
            var random = new Random(31);
            for (var i = 0; i < 70; i++)
            {
                var x = random.Next(12, Math.Max(13, width - 12));
                var y = random.Next(18, Math.Max(19, height - 20));
                var size = random.Next(2, 5);
                graphics.FillEllipse(starBrush, x, y, size, size);
            }

            using var moonBrush = new SolidBrush(Color.FromArgb(150, 244, 224, 172));
            using var skyBrush = new SolidBrush(Color.FromArgb(245, 39, 54, 82));
            var moonX = Math.Max(35, width - 115);
            graphics.FillEllipse(moonBrush, moonX, 75, 48, 48);
            graphics.FillEllipse(skyBrush, moonX + 16, 65, 45, 45);

            using var waveBrush = new SolidBrush(Color.FromArgb(38, 135, 174, 193));
            using var waveBrush2 = new SolidBrush(Color.FromArgb(30, 190, 204, 207));
            using var wave = new GraphicsPath();
            wave.AddBezier(0, height * 0.86f, width * 0.28f, height * 0.76f, width * 0.65f, height * 0.96f, width, height * 0.82f);
            wave.AddLine(width, height, 0, height);
            wave.CloseFigure();
            graphics.FillPath(waveBrush, wave);
            using var secondWave = new GraphicsPath();
            secondWave.AddBezier(0, height * 0.94f, width * 0.34f, height * 0.83f, width * 0.72f, height * 1.02f, width, height * 0.91f);
            secondWave.AddLine(width, height, 0, height);
            secondWave.CloseFigure();
            graphics.FillPath(waveBrush2, secondWave);
        }

        private static void DrawCityNight(Graphics graphics, int width, int height)
        {
            using var skylineBrush = new SolidBrush(Color.FromArgb(190, 22, 32, 52));
            using var distantBrush = new SolidBrush(Color.FromArgb(125, 36, 48, 68));
            using var windowBrush = new SolidBrush(Color.FromArgb(190, 246, 209, 137));
            using var coolWindowBrush = new SolidBrush(Color.FromArgb(145, 159, 205, 217));
            var random = new Random(83);
            var x = -18;
            while (x < width)
            {
                var buildingWidth = random.Next(38, 84);
                var buildingHeight = random.Next(85, Math.Max(86, Math.Min(250, height / 3)));
                var building = new Rectangle(x, height - buildingHeight, buildingWidth, buildingHeight);
                graphics.FillRectangle(x % 2 == 0 ? distantBrush : skylineBrush, building);
                for (var windowY = building.Top + 16; windowY < height - 18; windowY += 24)
                {
                    for (var windowX = building.Left + 10; windowX < building.Right - 8; windowX += 18)
                    {
                        if (random.Next(100) < 52)
                        {
                            graphics.FillRectangle(random.Next(2) == 0 ? windowBrush : coolWindowBrush, windowX, windowY, 5, 8);
                        }
                    }
                }
                x += buildingWidth - 2;
            }

            using var moonBrush = new SolidBrush(Color.FromArgb(180, 246, 225, 175));
            using var moonCutoutBrush = new SolidBrush(Color.FromArgb(250, 43, 58, 83));
            var moonX = Math.Max(50, width - 190);
            graphics.FillEllipse(moonBrush, moonX, 75, 58, 58);
            graphics.FillEllipse(moonCutoutBrush, moonX + 18, 64, 54, 54);

            using var starBrush = new SolidBrush(Color.FromArgb(145, 239, 226, 190));
            var stars = new[] { new Point(85, 72), new Point(175, 118), new Point(width / 2 + 30, 82), new Point(width - 255, 155), new Point(width / 3, 195) };
            foreach (var star in stars)
            {
                graphics.FillEllipse(starBrush, star.X, star.Y, 3, 3);
            }
        }

        private void clockTimer_Tick(object? sender, EventArgs e)
        {
            UpdateClock();
            var now = DateTime.Now;
            var currentTimeSlot = now.Hour / 3;
            if (IsTimeBasedTheme(backgroundTheme)
                && (currentTimeSlot != backgroundTimeSlot || now.Month != backgroundMonth))
            {
                backgroundTimeSlot = currentTimeSlot;
                backgroundMonth = now.Month;
                Invalidate();
            }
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
                StopAmbientSound();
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
            PlayAmbientSound();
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
            PlayAmbientSound();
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
            PlayAmbientSound();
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
                StopAmbientSound();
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

            var previousBackgroundTheme = backgroundTheme;
            backgroundTheme = settings.BackgroundTheme;
            backgroundTimeSlot = DateTime.Now.Hour / 3;
            backgroundMonth = DateTime.Now.Month;
            if (backgroundTheme == "窓:雪")
            {
                if (previousBackgroundTheme != backgroundTheme || !windowSnowStartedAtUtc.HasValue)
                {
                    windowSnowStartedAtUtc = DateTime.UtcNow;
                }
            }
            else
            {
                windowSnowStartedAtUtc = null;
            }

            if (backgroundTheme is "窓:雨" or "窓:雪")
            {
                if (previousBackgroundTheme != backgroundTheme)
                {
                    windowRainAnimationFrame = 0;
                }

                if (!windowRainAnimationTimer.Enabled)
                {
                    windowRainAnimationTimer.Start();
                }
            }
            else
            {
                windowRainAnimationTimer.Stop();
                windowRainAnimationFrame = 0;
            }
            BackColor = settings.BackgroundColor;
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
            ApplyAmbientSoundSettings(settings.AmbientSoundEnabled, settings.AmbientSoundPath, settings.AmbientSoundVolumePercent);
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
            AudioFileReader? reader = null;
            WaveOutEvent? player = null;
            var playbackGeneration = Volatile.Read(ref bgmPlaybackGeneration);
            try
            {
                reader = new AudioFileReader(path);
                player = new WaveOutEvent();
                player.Init(reader);
                bgmReader = reader;
                bgmPlayer = player;
                playingBgmPath = path;
                bgmLoopEnabled = true;
                player.PlaybackStopped += (_, args) =>
                {
                    if (args.Exception is not null)
                    {
                        if (playbackGeneration == Volatile.Read(ref bgmPlaybackGeneration))
                        {
                            BeginInvoke(() => MessageBox.Show(
                                $"BGMを再生できませんでした。MP3またはWAVファイルを確認してください。\n{args.Exception.Message}",
                                "再生エラー",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Error));
                        }
                        return;
                    }

                    if (bgmLoopEnabled && playbackGeneration == Volatile.Read(ref bgmPlaybackGeneration) && ReferenceEquals(bgmPlayer, player))
                    {
                        try
                        {
                            reader.Position = 0;
                            player.Play();
                        }
                        catch (ObjectDisposedException)
                        {
                        }
                        catch (InvalidOperationException) when (!bgmLoopEnabled || playbackGeneration != Volatile.Read(ref bgmPlaybackGeneration))
                        {
                        }
                    }
                };
                player.Play();
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or NAudio.MmException)
            {
                bgmLoopEnabled = false;
                player?.Dispose();
                reader?.Dispose();
                bgmPlayer = null;
                bgmReader = null;
                playingBgmPath = null;
                MessageBox.Show($"BGMを再生できませんでした。MP3またはWAVファイルを確認してください。\n{ex.Message}", "再生エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyAmbientSoundSettings(bool enabled, string path, int volumePercent)
        {
            ambientSoundEnabled = enabled;
            ambientSoundPath = path;
            ambientSoundPlayer.VolumePercent = volumePercent;
            if (!ambientSoundEnabled || !countdownTimer.Enabled)
            {
                StopAmbientSound();
                return;
            }

            PlayAmbientSound();
        }

        private void PlayAmbientSound()
        {
            if (!ambientSoundEnabled || string.IsNullOrWhiteSpace(ambientSoundPath) || !countdownTimer.Enabled)
            {
                StopAmbientSound();
                return;
            }

            if (!File.Exists(ambientSoundPath))
            {
                StopAmbientSound();
                MessageBox.Show($"環境音ファイルが見つかりません。\\n{ambientSoundPath}", "環境音設定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                ambientSoundPlayer.PlayLooping(ambientSoundPath);
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException or ArgumentException or NAudio.MmException)
            {
                MessageBox.Show($"環境音を再生できませんでした。MP3またはWAVファイルを確認してください。\\n{ex.Message}", "環境音再生エラー", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void StopAmbientSound()
        {
            ambientSoundPlayer.Stop();
        }

        private void StopBgm()
        {
            bgmLoopEnabled = false;
            Interlocked.Increment(ref bgmPlaybackGeneration);
            var player = bgmPlayer;
            var reader = bgmReader;
            bgmPlayer = null;
            bgmReader = null;
            playingBgmPath = null;
            player?.Stop();
            player?.Dispose();
            reader?.Dispose();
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
            StopAmbientSound();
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
