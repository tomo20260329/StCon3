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

        public Form1()
        {
            InitializeComponent();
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

            if (backgroundTheme.StartsWith("クラシック:", StringComparison.Ordinal))
            {
                DrawModernBackground(e.Graphics);
                return;
            }

            base.OnPaintBackground(e);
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

            backgroundTheme = settings.BackgroundTheme;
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
