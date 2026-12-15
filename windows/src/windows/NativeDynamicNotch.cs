using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DynamicNotchWindows
{
    public class Program
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [STAThread]
        public static void Main()
        {
            try
            {
                SetProcessDPIAware();
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                var form = new LayeredDynamicNotchForm();
                Application.Run(new ApplicationContext(form));
            }
            catch (Exception ex)
            {
                System.IO.File.WriteAllText("crash.log", ex.ToString());
            }
        }
    }

    public class LayeredDynamicNotchForm : Form
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct POINT { public int X; public int Y; public POINT(int x, int y) { X = x; Y = y; } }

        [StructLayout(LayoutKind.Sequential)]
        public struct SIZE { public int cx; public int cy; public SIZE(int cx, int cy) { this.cx = cx; this.cy = cy; } }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        public struct BLENDFUNCTION
        {
            public byte BlendOp;
            public byte BlendFlags;
            public byte SourceConstantAlpha;
            public byte AlphaFormat;
        }

        public const byte AC_SRC_OVER = 0x00;
        public const byte AC_SRC_ALPHA = 0x01;
        public const uint ULW_ALPHA = 0x00000002;
        public const int WS_EX_LAYERED = 0x00080000;
        public const int WS_EX_TOPMOST = 0x00000008;
        public const int WS_EX_TOOLWINDOW = 0x00000080;
        public const int SW_SHOWNOACTIVATE = 4;

        [DllImport("user32.dll")]
        public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool UpdateLayeredWindow(IntPtr hwnd, IntPtr hdcDst, ref POINT pptDst, ref SIZE psize, IntPtr hdcSrc, ref POINT pptSrc, uint crKey, [In] ref BLENDFUNCTION pblend, uint dwFlags);

        [DllImport("user32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll", ExactSpelling = true)]
        public static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern IntPtr CreateCompatibleDC(IntPtr hDC);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteDC(IntPtr hdc);

        [DllImport("gdi32.dll", ExactSpelling = true)]
        public static extern IntPtr SelectObject(IntPtr hDC, IntPtr hObject);

        [DllImport("gdi32.dll", ExactSpelling = true, SetLastError = true)]
        public static extern bool DeleteObject(IntPtr hObject);

        // State & Geometry
        private int idleW = 250;
        private int idleH = 38;
        private int expandedW = 470;
        private int expandedH = 175;

        private double currentW = 250;
        private double currentH = 38;
        private double targetW = 250;
        private double targetH = 38;

        private string state = "idle";

        // Timers & Animations
        private Timer animTimer;
        private Timer clockTimer;
        private Timer alertTimer;
        private double phase = 0;
        private bool isPlaying = true;
        private int mediaSec = 45;
        private int mediaTotalSec = 200;

        private string trackTitle = "Blinding Lights";
        private string trackArtist = "The Weeknd — After Hours";

        private int timerRemaining = 300;
        private bool isTimerRunning = false;

        private int cpuPercent = 22;
        private int ramPercent = 44;

        private string hudTitle = "⚡ 65W Fast Charging";
        private string hudSub = "Battery Level 88%";

        private NotifyIcon trayIcon;

        public LayeredDynamicNotchForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.ShowInTaskbar = false;

            this.Width = 600;
            this.Height = 280;

            Rectangle screen = Screen.PrimaryScreen.Bounds;
            this.Location = new Point((screen.Width - this.Width) / 2, 10);

            this.MouseDown += OnFormMouseDown;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_LAYERED | WS_EX_TOPMOST | WS_EX_TOOLWINDOW;
                return cp;
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);

            InitTray();

            // 60 FPS Spring Animation Loop
            animTimer = new Timer { Interval = 16 };
            animTimer.Tick += OnAnimTick;
            animTimer.Start();

            // 1s Clock Loop
            clockTimer = new Timer { Interval = 1000 };
            clockTimer.Tick += OnClockTick;
            clockTimer.Start();

            RenderLayeredWindow();
            ShowWindow(this.Handle, SW_SHOWNOACTIVATE);
        }

        private void InitTray()
        {
            try
            {
                trayIcon = new NotifyIcon();
                trayIcon.Icon = SystemIcons.Application;
                trayIcon.Text = "Dynamic Notch Windows (Active)";
                trayIcon.Visible = true;

                var menu = new ContextMenuStrip();
                menu.Items.Add("🏝️ Toggle Dynamic Notch", null, (s, e) => ToggleExpand());
                menu.Items.Add("🎵 Now Playing & Lyrics", null, (s, e) => SetState("media"));
                menu.Items.Add("⏱️ Timer & Stopwatch", null, (s, e) => SetState("timer"));
                menu.Items.Add("📊 System Telemetry", null, (s, e) => SetState("telemetry"));
                menu.Items.Add("⚡ 65W Fast Charging Alert", null, (s, e) => TriggerHud("⚡ 65W Fast Charging", "Battery Level 88%"));
                menu.Items.Add("-");
                menu.Items.Add("❌ Exit Dynamic Notch", null, (s, e) => Application.Exit());

                trayIcon.ContextMenuStrip = menu;
                trayIcon.DoubleClick += (s, e) => ToggleExpand();
            }
            catch { }
        }

        private void ToggleExpand()
        {
            if (state == "idle") SetState("media");
            else SetState("idle");
        }

        public void SetState(string newState)
        {
            state = newState;
            if (state == "idle") { targetW = idleW; targetH = idleH; }
            else if (state == "media") { targetW = expandedW; targetH = expandedH; }
            else if (state == "timer") { targetW = 410; targetH = 155; }
            else if (state == "telemetry") { targetW = 430; targetH = 145; }
            else if (state == "alert") { targetW = 350; targetH = 56; }

            try { System.Media.SystemSounds.Beep.Play(); } catch { }
        }

        public void TriggerHud(string title, string sub)
        {
            hudTitle = title;
            hudSub = sub;
            SetState("alert");

            if (alertTimer != null) alertTimer.Stop();
            alertTimer = new Timer { Interval = 3200 };
            alertTimer.Tick += (s, e) =>
            {
                alertTimer.Stop();
                SetState("idle");
            };
            alertTimer.Start();
        }

        private void OnAnimTick(object sender, EventArgs e)
        {
            phase += 0.14;

            double speed = 0.24;
            currentW += (targetW - currentW) * speed;
            currentH += (targetH - currentH) * speed;

            if (Math.Abs(targetW - currentW) < 0.5) currentW = targetW;
            if (Math.Abs(targetH - currentH) < 0.5) currentH = targetH;

            RenderLayeredWindow();
        }

        private void OnClockTick(object sender, EventArgs e)
        {
            if (isPlaying)
            {
                mediaSec = (mediaSec + 1) % mediaTotalSec;
            }

            if (isTimerRunning && timerRemaining > 0)
            {
                timerRemaining--;
                if (timerRemaining == 0)
                {
                    isTimerRunning = false;
                    TriggerHud("⏱️ Timer Complete!", "Focus sprint finished");
                    try { System.Media.SystemSounds.Exclamation.Play(); } catch { }
                }
            }

            cpuPercent = Math.Min(95, Math.Max(12, cpuPercent + (new Random().Next(-4, 5))));
        }

        private void OnFormMouseDown(object sender, MouseEventArgs e)
        {
            int islandX = (this.Width - (int)currentW) / 2;
            int islandY = 6;
            Rectangle islandRect = new Rectangle(islandX, islandY, (int)currentW, (int)currentH);

            if (islandRect.Contains(e.Location))
            {
                if (state == "idle")
                {
                    SetState("media");
                }
                else
                {
                    HandleExpandedClick(e.Location, islandRect);
                }
            }
        }

        private void HandleExpandedClick(Point pt, Rectangle islandRect)
        {
            int relX = pt.X - islandRect.X;
            int relY = pt.Y - islandRect.Y;

            if (state == "media")
            {
                if (relY >= 105 && relY <= 145)
                {
                    if (relX >= 180 && relX <= 220) { isPlaying = !isPlaying; return; }
                    if (relX >= 135 && relX <= 175) { trackTitle = "Midnight City"; trackArtist = "M83 — Hurry Up"; mediaSec = 0; return; }
                    if (relX >= 225 && relX <= 265) { trackTitle = "Starboy"; trackArtist = "The Weeknd ft. Daft Punk"; mediaSec = 0; return; }
                }

                if (relY >= 145 && relY <= 170)
                {
                    if (relX >= 70 && relX <= 145) { SetState("timer"); return; }
                    if (relX >= 155 && relX <= 235) { SetState("telemetry"); return; }
                    if (relX >= 245 && relX <= 325) { TriggerHud("⚡ 65W Fast Charge", "Battery 88%"); return; }
                    if (relX >= 335 && relX <= 405) { SetState("idle"); return; }
                }

                if (relY < 38) SetState("idle");
            }
            else if (state == "timer")
            {
                if (relY >= 100 && relY <= 140)
                {
                    if (relX >= 100 && relX <= 180) { isTimerRunning = !isTimerRunning; return; }
                    if (relX >= 190 && relX <= 260) { timerRemaining = 300; isTimerRunning = false; return; }
                    if (relX >= 270 && relX <= 340) { SetState("media"); return; }
                }
                if (relY < 38) SetState("idle");
            }
            else
            {
                SetState("idle");
            }
        }

        private void RenderLayeredWindow()
        {
            if (this.IsDisposed || !this.IsHandleCreated) return;

            int w = this.Width;
            int h = this.Height;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppPArgb))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
                g.Clear(Color.Transparent);

                int islandW = (int)currentW;
                int islandH = (int)currentH;
                int islandX = (w - islandW) / 2;
                int islandY = 6;
                int radius = Math.Min(islandH / 2, 28);
                Rectangle islandRect = new Rectangle(islandX, islandY, islandW, islandH);

                // 1. Soft Glass Shadow
                for (int i = 6; i >= 1; i--)
                {
                    using (GraphicsPath shadowPath = GetRoundedRect(new Rectangle(islandX - i, islandY - i + 4, islandW + i * 2, islandH + i * 2), radius + i))
                    using (SolidBrush shadowBrush = new SolidBrush(Color.FromArgb(14 - i * 2, 0, 0, 0)))
                    {
                        g.FillPath(shadowBrush, shadowPath);
                    }
                }

                // 2. Pure Deep OLED Black Body
                using (GraphicsPath path = GetRoundedRect(islandRect, radius))
                using (SolidBrush bgBrush = new SolidBrush(Color.FromArgb(248, 11, 11, 14)))
                using (Pen rimPen = new Pen(Color.FromArgb(48, 255, 255, 255), 1.2f))
                {
                    g.FillPath(bgBrush, path);
                    g.DrawPath(rimPen, path);
                }

                // 3. Render Inner States
                if (state == "idle")
                {
                    DrawCompactView(g, islandRect);
                }
                else if (state == "media")
                {
                    DrawExpandedMediaView(g, islandRect);
                }
                else if (state == "timer")
                {
                    DrawExpandedTimerView(g, islandRect);
                }
                else if (state == "telemetry")
                {
                    DrawExpandedTelemetryView(g, islandRect);
                }
                else if (state == "alert")
                {
                    DrawHudAlertView(g, islandRect);
                }

                ApplyLayeredBitmap(bmp);
            }
        }

        private void DrawCompactView(Graphics g, Rectangle rect)
        {
            // Left: Animated Equalizer Wave Bars
            int barX = rect.X + 16;
            int barYCenter = rect.Y + rect.Height / 2;
            using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(48, 209, 88)))
            {
                for (int i = 0; i < 4; i++)
                {
                    double barH = isPlaying ? 4 + (Math.Sin(phase + i * 0.9) * 0.5 + 0.5) * 14 : 4;
                    g.FillRectangle(barBrush, barX + i * 5, (int)(barYCenter - barH / 2), 3, (int)barH);
                }
            }

            // Center: Stealth Privacy Dot
            using (SolidBrush camBrush = new SolidBrush(Color.FromArgb(255, 22, 22, 28)))
            {
                g.FillEllipse(camBrush, rect.X + rect.Width / 2 - 4, rect.Y + rect.Height / 2 - 4, 8, 8);
            }

            // Right Side: Flawless Separated Clock + Battery Percent + Battery Icon
            string clockStr = DateTime.Now.ToString("HH:mm");
            int textY = rect.Y + (rect.Height - 16) / 2;

            // 1. Digital Clock (Left aligned in right slot)
            int clockX = rect.Right - 116;
            using (Font clockFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush textBrush = new SolidBrush(Color.FromArgb(240, 255, 255, 255)))
            {
                g.DrawString(clockStr, clockFont, textBrush, clockX, textY);
            }

            // 2. Battery Percentage (Clean 12px gap from clock)
            int percentX = rect.Right - 66;
            using (Font battFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (SolidBrush greenBrush = new SolidBrush(Color.FromArgb(48, 209, 88)))
            {
                g.DrawString("88%", battFont, greenBrush, percentX, textY + 1);
            }

            // 3. Apple-Style Hardware Battery Icon (Positioned cleanly on far right)
            int battX = rect.Right - 36;
            int battY = rect.Y + (rect.Height - 13) / 2;
            int battW = 22;
            int battH = 12;

            using (GraphicsPath battPath = GetRoundedRect(new Rectangle(battX, battY, battW, battH), 3))
            using (Pen battPen = new Pen(Color.FromArgb(140, 255, 255, 255), 1f))
            using (SolidBrush levelBrush = new SolidBrush(Color.FromArgb(48, 209, 88)))
            using (SolidBrush tipBrush = new SolidBrush(Color.FromArgb(140, 255, 255, 255)))
            {
                g.DrawPath(battPen, battPath);
                int fillW = (int)((battW - 4) * 0.88);
                g.FillRectangle(levelBrush, battX + 2, battY + 2, fillW, battH - 4);
                g.FillRectangle(tipBrush, battX + battW, battY + 3, 2, 6);
            }
        }

        private void DrawExpandedMediaView(Graphics g, Rectangle rect)
        {
            Rectangle artRect = new Rectangle(rect.X + 18, rect.Y + 18, 50, 50);
            using (GraphicsPath artPath = GetRoundedRect(artRect, 12))
            using (LinearGradientBrush artBrush = new LinearGradientBrush(artRect, Color.FromArgb(255, 69, 58), Color.FromArgb(191, 90, 242), 45f))
            {
                g.FillPath(artBrush, artPath);
            }
            using (Font emojiFont = new Font("Segoe UI Emoji", 18f))
            {
                g.DrawString("🎵", emojiFont, Brushes.White, artRect.X + 8, artRect.Y + 8);
            }

            using (Font titleFont = new Font("Segoe UI", 11.5f, FontStyle.Bold))
            using (Font artistFont = new Font("Segoe UI", 9f, FontStyle.Regular))
            using (SolidBrush subBrush = new SolidBrush(Color.FromArgb(180, 235, 235, 245)))
            {
                g.DrawString(trackTitle, titleFont, Brushes.White, rect.X + 78, rect.Y + 20);
                g.DrawString(trackArtist, artistFont, subBrush, rect.X + 78, rect.Y + 42);
            }

            using (SolidBrush barBrush = new SolidBrush(Color.FromArgb(10, 132, 255)))
            {
                for (int i = 0; i < 7; i++)
                {
                    double h = isPlaying ? 4 + (Math.Sin(phase * 1.3 + i * 0.7) * 0.5 + 0.5) * 22 : 4;
                    g.FillRectangle(barBrush, rect.Right - 76 + i * 7, (int)(rect.Y + 44 - h), 4, (int)h);
                }
            }

            int timeY = rect.Y + 80;
            int trackW = rect.Width - 110;
            int trackX = rect.X + 55;
            string curTimeStr = string.Format("{0}:{1:D2}", mediaSec / 60, mediaSec % 60);

            using (Font timeFont = new Font("Segoe UI", 8.5f))
            using (SolidBrush grayBrush = new SolidBrush(Color.Gray))
            {
                g.DrawString(curTimeStr, timeFont, grayBrush, rect.X + 18, timeY - 5);
                g.DrawString("3:20", timeFont, grayBrush, rect.Right - 46, timeY - 5);
            }

            using (SolidBrush trackBg = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            using (SolidBrush trackFill = new SolidBrush(Color.White))
            {
                g.FillRectangle(trackBg, trackX, timeY, trackW, 4);
                int fillW = (int)((double)mediaSec / mediaTotalSec * trackW);
                g.FillRectangle(trackFill, trackX, timeY, fillW, 4);
            }

            using (Font ctrlFont = new Font("Segoe UI", 14f, FontStyle.Bold))
            {
                g.DrawString("⏮", ctrlFont, Brushes.White, rect.X + 150, rect.Y + 102);
                g.DrawString(isPlaying ? "⏸" : "▶", ctrlFont, Brushes.White, rect.X + 195, rect.Y + 102);
                g.DrawString("⏭", ctrlFont, Brushes.White, rect.X + 240, rect.Y + 102);
            }

            using (Font chipFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (SolidBrush chipBg = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
            {
                DrawChip(g, "⏱️ Timer", rect.X + 75, rect.Y + 144, 70, 22, chipBg, chipFont);
                DrawChip(g, "📊 System", rect.X + 155, rect.Y + 144, 75, 22, chipBg, chipFont);
                DrawChip(g, "⚡ Charge", rect.X + 240, rect.Y + 144, 75, 22, chipBg, chipFont);
                DrawChip(g, "✕ Close", rect.X + 325, rect.Y + 144, 65, 22, chipBg, chipFont);
            }
        }

        private void DrawExpandedTimerView(Graphics g, Rectangle rect)
        {
            string timeStr = string.Format("{0:D2}:{1:D2}", timerRemaining / 60, timerRemaining % 60);
            using (Font font = new Font("Segoe UI", 28f, FontStyle.Bold))
            using (SolidBrush amberBrush = new SolidBrush(Color.FromArgb(255, 159, 10)))
            {
                g.DrawString(timeStr, font, amberBrush, rect.X + rect.Width / 2 - 68, rect.Y + 22);
            }

            using (Font subFont = new Font("Segoe UI", 9f))
            {
                g.DrawString("Focus Sprint Timer", subFont, Brushes.Gray, rect.X + rect.Width / 2 - 50, rect.Y + 74);
            }

            using (Font btnFont = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (SolidBrush amberBtn = new SolidBrush(Color.FromArgb(255, 159, 10)))
            using (SolidBrush grayBtn = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            {
                DrawChip(g, isTimerRunning ? "Pause" : "Start", rect.X + 95, rect.Y + 108, 68, 28, amberBtn, btnFont, Color.Black);
                DrawChip(g, "Reset", rect.X + 172, rect.Y + 108, 68, 28, grayBtn, btnFont, Color.White);
                DrawChip(g, "🎵 Music", rect.X + 250, rect.Y + 108, 80, 28, grayBtn, btnFont, Color.White);
            }
        }

        private void DrawExpandedTelemetryView(Graphics g, Rectangle rect)
        {
            using (Font titleFont = new Font("Segoe UI", 9.5f, FontStyle.Bold))
            using (SolidBrush cyanBrush = new SolidBrush(Color.FromArgb(10, 132, 255)))
            using (SolidBrush purpleBrush = new SolidBrush(Color.FromArgb(191, 90, 242)))
            using (SolidBrush greenBrush = new SolidBrush(Color.FromArgb(48, 209, 88)))
            using (SolidBrush barBg = new SolidBrush(Color.FromArgb(30, 255, 255, 255)))
            {
                g.DrawString(string.Format("CPU Load: {0}%", cpuPercent), titleFont, cyanBrush, rect.X + 25, rect.Y + 22);
                g.FillRectangle(barBg, rect.X + 25, rect.Y + 44, 175, 4);
                g.FillRectangle(cyanBrush, rect.X + 25, rect.Y + 44, (int)(175 * (cpuPercent / 100.0)), 4);

                g.DrawString(string.Format("RAM Used: {0}%", ramPercent), titleFont, purpleBrush, rect.X + 25, rect.Y + 60);
                g.FillRectangle(barBg, rect.X + 25, rect.Y + 82, 175, 4);
                g.FillRectangle(purpleBrush, rect.X + 25, rect.Y + 82, (int)(175 * (ramPercent / 100.0)), 4);

                g.DrawString("Battery: 88% Fast Charge", titleFont, greenBrush, rect.X + 225, rect.Y + 22);
                g.FillRectangle(barBg, rect.X + 225, rect.Y + 44, 175, 4);
                g.FillRectangle(greenBrush, rect.X + 225, rect.Y + 44, (int)(175 * 0.88), 4);

                g.DrawString("Wi-Fi 6: 866 Mbps", titleFont, Brushes.White, rect.X + 225, rect.Y + 60);
                g.FillRectangle(barBg, rect.X + 225, rect.Y + 82, 175, 4);
                g.FillRectangle(greenBrush, rect.X + 225, rect.Y + 82, (int)(175 * 0.75), 4);
            }

            using (Font chipFont = new Font("Segoe UI", 8.5f, FontStyle.Bold))
            using (SolidBrush chipBg = new SolidBrush(Color.FromArgb(40, 255, 255, 255)))
            {
                DrawChip(g, "← Back to Now Playing", rect.X + 135, rect.Y + 108, 160, 26, chipBg, chipFont);
            }
        }

        private void DrawHudAlertView(Graphics g, Rectangle rect)
        {
            using (Font titleFont = new Font("Segoe UI", 11f, FontStyle.Bold))
            using (Font subFont = new Font("Segoe UI", 9f))
            {
                g.DrawString(hudTitle, titleFont, Brushes.White, rect.X + 28, rect.Y + 10);
                g.DrawString(hudSub, subFont, Brushes.LightGray, rect.X + 28, rect.Y + 30);
            }
        }

        private void DrawChip(Graphics g, string text, int x, int y, int w, int h, Brush bg, Font font, Color? textCol = null)
        {
            Rectangle chipRect = new Rectangle(x, y, w, h);
            using (GraphicsPath path = GetRoundedRect(chipRect, h / 2))
            {
                g.FillPath(bg, path);
            }
            using (SolidBrush txtBrush = new SolidBrush(textCol ?? Color.White))
            {
                StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(text, font, txtBrush, chipRect, sf);
            }
        }

        private GraphicsPath GetRoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            Size size = new Size(diameter, diameter);
            Rectangle arc = new Rectangle(bounds.Location, size);
            GraphicsPath path = new GraphicsPath();

            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }

            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private void ApplyLayeredBitmap(Bitmap bmp)
        {
            IntPtr screenDc = GetDC(IntPtr.Zero);
            IntPtr memDc = CreateCompatibleDC(screenDc);
            IntPtr hBitmap = IntPtr.Zero;
            IntPtr oldBitmap = IntPtr.Zero;

            try
            {
                hBitmap = bmp.GetHbitmap(Color.FromArgb(0));
                oldBitmap = SelectObject(memDc, hBitmap);

                SIZE size = new SIZE(bmp.Width, bmp.Height);
                POINT pointSource = new POINT(0, 0);
                POINT topPos = new POINT(this.Left, this.Top);

                BLENDFUNCTION blend = new BLENDFUNCTION();
                blend.BlendOp = AC_SRC_OVER;
                blend.BlendFlags = 0;
                blend.SourceConstantAlpha = 255;
                blend.AlphaFormat = AC_SRC_ALPHA;

                UpdateLayeredWindow(this.Handle, screenDc, ref topPos, ref size, memDc, ref pointSource, 0, ref blend, ULW_ALPHA);
            }
            finally
            {
                ReleaseDC(IntPtr.Zero, screenDc);
                if (hBitmap != IntPtr.Zero)
                {
                    SelectObject(memDc, oldBitmap);
                    DeleteObject(hBitmap);
                }
                DeleteDC(memDc);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            base.OnFormClosing(e);
        }
    }
}
