using System;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;

namespace DynamicNotchWindows
{
    static class Program
    {
        [DllImport("user32.dll")]
        public static extern bool SetProcessDPIAware();

        [STAThread]
        static void Main()
        {
            try
            {
                SetProcessDPIAware();
            }
            catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainWindow());
        }
    }

    public class MainWindow : Form
    {
        private WebBrowser webBrowser;
        private NotifyIcon trayIcon;
        private ContextMenuStrip trayMenu;
        private HttpListener httpListener;
        private Thread serverThread;
        private int serverPort = 49221;
        private string appDir;

        public MainWindow()
        {
            appDir = AppDomain.CurrentDomain.BaseDirectory;

            // Window Styling: Top-Most Frameless Overlay
            this.FormBorderStyle = FormBorderStyle.None;
            this.StartPosition = FormStartPosition.Manual;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.BackColor = Color.FromArgb(8, 8, 10);
            this.DoubleBuffered = true;

            // Positioning across top of primary screen
            Rectangle screenBounds = Screen.PrimaryScreen.Bounds;
            this.Location = new Point(0, 0);
            this.Size = new Size(screenBounds.Width, screenBounds.Height);

            // Tray Icon
            InitTray();

            // Local HTTP Server to serve HTML5, ES6 Modules & Audio API
            StartLocalServer();

            // Embedded Browser Control
            InitBrowser();

            // Set modern IE11/Edge browser emulation in registry if needed
            SetBrowserFeatureControl();
        }

        private void InitTray()
        {
            trayMenu = new ContextMenuStrip();
            trayMenu.Items.Add("🏝️ Dynamic Notch: Open / Show", null, (s, e) => { this.Show(); this.BringToFront(); });
            trayMenu.Items.Add("🎵 Media Player & Lyrics", null, (s, e) => { ExecuteScript("window.dynamicNotch.setActivity('media');"); });
            trayMenu.Items.Add("⏱️ Timer & Stopwatch", null, (s, e) => { ExecuteScript("window.dynamicNotch.setActivity('timer');"); });
            trayMenu.Items.Add("📊 System Telemetry", null, (s, e) => { ExecuteScript("window.dynamicNotch.setActivity('telemetry');"); });
            trayMenu.Items.Add("⚡ Trigger Fast Charging HUD", null, (s, e) => { ExecuteScript("window.dynamicNotch.hud.trigger('charging');"); });
            trayMenu.Items.Add("-");
            trayMenu.Items.Add("🌐 Open in Default Web Browser", null, (s, e) => { Process.Start("http://localhost:" + serverPort + "/index.html"); });
            trayMenu.Items.Add("❌ Exit Dynamic Notch", null, (s, e) => { Application.Exit(); });

            trayIcon = new NotifyIcon();
            trayIcon.Text = "Dynamic Notch & Island Windows";
            trayIcon.Icon = SystemIcons.Application;
            trayIcon.ContextMenuStrip = trayMenu;
            trayIcon.Visible = true;
            trayIcon.DoubleClick += (s, e) => { this.Show(); this.BringToFront(); };
        }

        private void InitBrowser()
        {
            webBrowser = new WebBrowser();
            webBrowser.Dock = DockStyle.Fill;
            webBrowser.IsWebBrowserContextMenuEnabled = false;
            webBrowser.WebBrowserShortcutsEnabled = true;
            webBrowser.ScriptErrorsSuppressed = true;
            webBrowser.ScrollBarsEnabled = false;

            this.Controls.Add(webBrowser);

            // Navigate to local server
            webBrowser.Navigate("http://localhost:" + serverPort + "/index.html");
        }

        private void ExecuteScript(string script)
        {
            try
            {
                if (webBrowser != null && webBrowser.Document != null)
                {
                    webBrowser.Document.InvokeScript("eval", new object[] { script });
                }
            }
            catch { }
        }

        private void StartLocalServer()
        {
            serverThread = new Thread(() =>
            {
                while (serverPort < 49300)
                {
                    try
                    {
                        httpListener = new HttpListener();
                        httpListener.Prefixes.Add("http://localhost:" + serverPort + "/");
                        httpListener.Prefixes.Add("http://127.0.0.1:" + serverPort + "/");
                        httpListener.Start();
                        break;
                    }
                    catch
                    {
                        serverPort++;
                    }
                }

                while (httpListener != null && httpListener.IsListening)
                {
                    try
                    {
                        var context = httpListener.GetContext();
                        ProcessRequest(context);
                    }
                    catch { }
                }
            });
            serverThread.IsBackground = true;
            serverThread.Start();
        }

        private void ProcessRequest(HttpListenerContext context)
        {
            string urlPath = context.Request.Url.AbsolutePath.TrimStart('/');
            if (string.IsNullOrEmpty(urlPath)) urlPath = "index.html";

            string filePath = Path.Combine(appDir, urlPath.Replace('/', Path.DirectorySeparatorChar));

            // Check scratch/dynamic-notch-windows directory fallback
            if (!File.Exists(filePath))
            {
                string altPath = Path.Combine(appDir, "..", urlPath.Replace('/', Path.DirectorySeparatorChar));
                if (File.Exists(altPath)) filePath = altPath;
            }

            if (File.Exists(filePath))
            {
                byte[] bytes = File.ReadAllBytes(filePath);
                string ext = Path.GetExtension(filePath).ToLower();

                string mime = "application/octet-stream";
                if (ext == ".html") mime = "text/html; charset=utf-8";
                else if (ext == ".css") mime = "text/css; charset=utf-8";
                else if (ext == ".js") mime = "application/javascript; charset=utf-8";
                else if (ext == ".json") mime = "application/json; charset=utf-8";
                else if (ext == ".png") mime = "image/png";
                else if (ext == ".jpg" || ext == ".jpeg") mime = "image/jpeg";
                else if (ext == ".svg") mime = "image/svg+xml";

                context.Response.ContentType = mime;
                context.Response.ContentLength64 = bytes.Length;
                context.Response.OutputStream.Write(bytes, 0, bytes.Length);
            }
            else
            {
                context.Response.StatusCode = 404;
            }
            context.Response.OutputStream.Close();
        }

        private void SetBrowserFeatureControl()
        {
            try
            {
                string appName = Path.GetFileName(Process.GetCurrentProcess().MainModule.FileName);
                using (var key = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Internet Explorer\Main\FeatureControl\FEATURE_BROWSER_EMULATION"))
                {
                    if (key != null)
                    {
                        key.SetValue(appName, 11001, Microsoft.Win32.RegistryValueKind.DWord);
                    }
                }
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (trayIcon != null)
            {
                trayIcon.Visible = false;
                trayIcon.Dispose();
            }
            if (httpListener != null)
            {
                try { httpListener.Stop(); } catch { }
            }
            base.OnFormClosing(e);
        }
    }
}
