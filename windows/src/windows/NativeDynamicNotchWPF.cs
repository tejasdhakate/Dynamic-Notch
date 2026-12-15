using System;
using System.IO;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace DynamicNotchWindows
{
    public class Program
    {
        [STAThread]
        public static void Main()
        {
            try
            {
                var app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;
                var window = new NotchOverlayWindow();
                window.Show();
                app.Run(window);
            }
            catch (Exception ex)
            {
                File.WriteAllText("error.log", ex.ToString());
                System.Windows.Forms.MessageBox.Show("Dynamic Notch Error: " + ex.Message);
            }
        }
    }

    public class NotchOverlayWindow : Window
    {
        // UI Layout Elements
        private Border islandBorder;
        private Grid rootGrid;
        private Grid compactGrid;
        private Grid expandedMediaGrid;
        private Grid expandedTimerGrid;
        private Grid expandedTelemetryGrid;
        private Grid hudAlertGrid;
        
        // Compact elements
        private TextBlock txtCompactClock;
        private TextBlock txtCompactBattery;
        private StackPanel compactAudioBars;
        private Rectangle[] audioBarsCompact;

        // Expanded Media elements
        private TextBlock txtTrackTitle;
        private TextBlock txtTrackArtist;
        private TextBlock txtTimeCurrent;
        private TextBlock txtTimeTotal;
        private ProgressBar mediaProgressBar;
        private StackPanel mediaVisualizerBars;
        private Rectangle[] audioBarsExpanded;
        private Button btnPlayPause;

        // Expanded Timer elements
        private TextBlock txtTimerDigits;
        private Button btnTimerToggle;
        private int timerSeconds = 300;
        private bool timerRunning = false;

        // Expanded Telemetry elements
        private TextBlock txtCpuVal;
        private ProgressBar barCpu;
        private TextBlock txtRamVal;
        private ProgressBar barRam;
        private TextBlock txtBatteryVal;
        private ProgressBar barBattery;

        // HUD Alert elements
        private TextBlock txtHudTitle;
        private TextBlock txtHudSub;
        private ProgressBar hudBar;

        // State & Timers
        private string currentState = "idle";
        private DispatcherTimer animTimer;
        private DispatcherTimer clockTimer;
        private DispatcherTimer hudDismissTimer;
        private PerformanceCounter cpuCounter;
        private Random rng = new Random();
        private double phase = 0;
        private bool isMediaPlaying = true;
        private int mediaCurrentSec = 45;
        private int mediaTotalSec = 200;

        // Tray Icon
        private System.Windows.Forms.NotifyIcon notifyIcon;

        // Win32 API
        [DllImport("user32.dll")]
        public static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        public static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_TOPMOST = 0x00000008;

        public NotchOverlayWindow()
        {
            // Window Setup: Fully Transparent Desktop Overlay
            this.WindowStyle = WindowStyle.None;
            this.AllowsTransparency = true;
            this.Background = Brushes.Transparent;
            this.Topmost = true;
            this.ShowInTaskbar = false;
            this.ResizeMode = ResizeMode.NoResize;

            // Fit top screen area
            double screenW = SystemParameters.PrimaryScreenWidth;
            this.Width = 600;
            this.Height = 360;
            this.Left = (screenW - this.Width) / 2;
            this.Top = 12;

            BuildUI();
            InitTimers();
            InitTray();

            this.Loaded += (s, e) =>
            {
                try
                {
                    var helper = new System.Windows.Interop.WindowInteropHelper(this);
                    int exStyle = GetWindowLong(helper.Handle, GWL_EXSTYLE);
                    SetWindowLong(helper.Handle, GWL_EXSTYLE, exStyle | WS_EX_TOOLWINDOW | WS_EX_TOPMOST);
                }
                catch { }
            };
        }

        private void BuildUI()
        {
            rootGrid = new Grid();
            rootGrid.HorizontalAlignment = HorizontalAlignment.Center;
            rootGrid.VerticalAlignment = VerticalAlignment.Top;

            // Dynamic Island Capsule Container
            islandBorder = new Border
            {
                Width = 210,
                Height = 36,
                CornerRadius = new CornerRadius(18),
                Background = new SolidColorBrush(Color.FromArgb(246, 10, 10, 12)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(50, 255, 255, 255)),
                BorderThickness = new Thickness(1),
                Cursor = Cursors.Hand,
                ClipToBounds = true,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 25,
                    ShadowDepth = 6,
                    Opacity = 0.85
                }
            };

            islandBorder.MouseLeftButtonDown += OnIslandClick;
            islandBorder.MouseMove += OnIslandMouseMove;

            var contentGrid = new Grid { Margin = new Thickness(12, 0, 12, 0) };

            BuildCompactView(contentGrid);
            BuildExpandedMediaView(contentGrid);
            BuildExpandedTimerView(contentGrid);
            BuildExpandedTelemetryView(contentGrid);
            BuildHudAlertView(contentGrid);

            islandBorder.Child = contentGrid;
            rootGrid.Children.Add(islandBorder);
            this.Content = rootGrid;
        }

        private void BuildCompactView(Grid parent)
        {
            compactGrid = new Grid { Visibility = Visibility.Visible, VerticalAlignment = VerticalAlignment.Center };

            var col1 = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) };
            var col2 = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            var col3 = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Auto) };
            compactGrid.ColumnDefinitions.Add(col1);
            compactGrid.ColumnDefinitions.Add(col2);
            compactGrid.ColumnDefinitions.Add(col3);

            // Left: Animated Audio Equalizer Bars
            compactAudioBars = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            audioBarsCompact = new Rectangle[4];
            for (int i = 0; i < 4; i++)
            {
                audioBarsCompact[i] = new Rectangle
                {
                    Width = 3,
                    Height = 8,
                    Fill = new SolidColorBrush(Color.FromRgb(48, 209, 88)),
                    Margin = new Thickness(1.5, 0, 1.5, 0),
                    RadiusX = 1.5,
                    RadiusY = 1.5
                };
                compactAudioBars.Children.Add(audioBarsCompact[i]);
            }
            Grid.SetColumn(compactAudioBars, 0);
            compactGrid.Children.Add(compactAudioBars);

            // Center: Stealth Camera Dot
            var cameraDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = new SolidColorBrush(Color.FromArgb(255, 18, 18, 22)),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(cameraDot, 1);
            compactGrid.Children.Add(cameraDot);

            // Right: Clock & Battery Pill
            var rightPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            txtCompactClock = new TextBlock
            {
                Text = DateTime.Now.ToString("HH:mm"),
                Foreground = new SolidColorBrush(Color.FromArgb(200, 255, 255, 255)),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            txtCompactBattery = new TextBlock
            {
                Text = "88%",
                Foreground = new SolidColorBrush(Color.FromRgb(48, 209, 88)),
                FontSize = 11,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            rightPanel.Children.Add(txtCompactClock);
            rightPanel.Children.Add(txtCompactBattery);
            Grid.SetColumn(rightPanel, 2);
            compactGrid.Children.Add(rightPanel);

            parent.Children.Add(compactGrid);
        }

        private void BuildExpandedMediaView(Grid parent)
        {
            expandedMediaGrid = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(4, 12, 4, 12) };

            var row1 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            var row2 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            var row3 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            var row4 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            expandedMediaGrid.RowDefinitions.Add(row1);
            expandedMediaGrid.RowDefinitions.Add(row2);
            expandedMediaGrid.RowDefinitions.Add(row3);
            expandedMediaGrid.RowDefinitions.Add(row4);

            var headerGrid = new Grid();
            var colArt = new ColumnDefinition { Width = new GridLength(52) };
            var colInfo = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            var colVis = new ColumnDefinition { Width = new GridLength(70) };
            headerGrid.ColumnDefinitions.Add(colArt);
            headerGrid.ColumnDefinitions.Add(colInfo);
            headerGrid.ColumnDefinitions.Add(colVis);

            var albumArt = new Border
            {
                Width = 48,
                Height = 48,
                CornerRadius = new CornerRadius(10),
                Background = new LinearGradientBrush(Color.FromRgb(255, 69, 58), Color.FromRgb(191, 90, 242), 45),
                HorizontalAlignment = HorizontalAlignment.Left
            };
            var artText = new TextBlock
            {
                Text = "🎵",
                FontSize = 22,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            albumArt.Child = artText;
            Grid.SetColumn(albumArt, 0);
            headerGrid.Children.Add(albumArt);

            var textPanel = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0) };
            txtTrackTitle = new TextBlock
            {
                Text = "Blinding Lights",
                Foreground = Brushes.White,
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            txtTrackArtist = new TextBlock
            {
                Text = "The Weeknd — After Hours",
                Foreground = new SolidColorBrush(Color.FromArgb(180, 235, 235, 245)),
                FontSize = 11,
                Margin = new Thickness(0, 2, 0, 0),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            textPanel.Children.Add(txtTrackTitle);
            textPanel.Children.Add(txtTrackArtist);
            Grid.SetColumn(textPanel, 1);
            headerGrid.Children.Add(textPanel);

            mediaVisualizerBars = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            audioBarsExpanded = new Rectangle[8];
            for (int i = 0; i < 8; i++)
            {
                audioBarsExpanded[i] = new Rectangle
                {
                    Width = 4,
                    Height = 16,
                    Fill = new SolidColorBrush(Color.FromRgb(10, 132, 255)),
                    Margin = new Thickness(2, 0, 2, 0),
                    RadiusX = 2,
                    RadiusY = 2
                };
                mediaVisualizerBars.Children.Add(audioBarsExpanded[i]);
            }
            Grid.SetColumn(mediaVisualizerBars, 2);
            headerGrid.Children.Add(mediaVisualizerBars);

            Grid.SetRow(headerGrid, 0);
            expandedMediaGrid.Children.Add(headerGrid);

            var timeRow = new Grid { Margin = new Thickness(0, 12, 0, 4) };
            var colT1 = new ColumnDefinition { Width = new GridLength(35) };
            var colT2 = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            var colT3 = new ColumnDefinition { Width = new GridLength(35) };
            timeRow.ColumnDefinitions.Add(colT1);
            timeRow.ColumnDefinitions.Add(colT2);
            timeRow.ColumnDefinitions.Add(colT3);

            txtTimeCurrent = new TextBlock { Text = "0:45", Foreground = Brushes.Gray, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Left };
            txtTimeTotal = new TextBlock { Text = "3:20", Foreground = Brushes.Gray, FontSize = 10, HorizontalAlignment = HorizontalAlignment.Right };
            mediaProgressBar = new ProgressBar { Height = 4, Value = 25, Maximum = 100, Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), BorderThickness = new Thickness(0) };

            Grid.SetColumn(txtTimeCurrent, 0);
            Grid.SetColumn(mediaProgressBar, 1);
            Grid.SetColumn(txtTimeTotal, 2);
            timeRow.Children.Add(txtTimeCurrent);
            timeRow.Children.Add(mediaProgressBar);
            timeRow.Children.Add(txtTimeTotal);

            Grid.SetRow(timeRow, 1);
            expandedMediaGrid.Children.Add(timeRow);

            var ctrlRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 8, 0, 0) };

            var btnPrev = CreateIconBtn("⏮", 14);
            btnPrev.Click += (s, e) => { e.Handled = true; PrevTrack(); };

            btnPlayPause = CreateIconBtn("▶", 18);
            btnPlayPause.Width = 38;
            btnPlayPause.Height = 38;
            btnPlayPause.Background = Brushes.White;
            btnPlayPause.Foreground = Brushes.Black;
            btnPlayPause.Click += (s, e) => { e.Handled = true; TogglePlayPause(); };

            var btnNext = CreateIconBtn("⏭", 14);
            btnNext.Click += (s, e) => { e.Handled = true; NextTrack(); };

            ctrlRow.Children.Add(btnPrev);
            ctrlRow.Children.Add(btnPlayPause);
            ctrlRow.Children.Add(btnNext);

            Grid.SetRow(ctrlRow, 2);
            expandedMediaGrid.Children.Add(ctrlRow);

            var chipRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
            chipRow.Children.Add(CreateActivityChip("⏱️ Timer", "timer"));
            chipRow.Children.Add(CreateActivityChip("📊 Telemetry", "telemetry"));
            chipRow.Children.Add(CreateActivityChip("⚡ Charge HUD", "charging"));
            chipRow.Children.Add(CreateActivityChip("🎧 AirPods HUD", "airpods"));

            Grid.SetRow(chipRow, 3);
            expandedMediaGrid.Children.Add(chipRow);

            parent.Children.Add(expandedMediaGrid);
        }

        private void BuildExpandedTimerView(Grid parent)
        {
            expandedTimerGrid = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(8, 14, 8, 14) };

            var row1 = new RowDefinition { Height = new GridLength(1, GridUnitType.Star) };
            var row2 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            expandedTimerGrid.RowDefinitions.Add(row1);
            expandedTimerGrid.RowDefinitions.Add(row2);

            var timerHeader = new StackPanel { HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            txtTimerDigits = new TextBlock
            {
                Text = "05:00",
                Foreground = new SolidColorBrush(Color.FromRgb(255, 159, 10)),
                FontSize = 32,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center
            };
            var timerSub = new TextBlock
            {
                Text = "Focus Sprint Timer",
                Foreground = Brushes.Gray,
                FontSize = 11,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 2, 0, 0)
            };
            timerHeader.Children.Add(txtTimerDigits);
            timerHeader.Children.Add(timerSub);
            Grid.SetRow(timerHeader, 0);
            expandedTimerGrid.Children.Add(timerHeader);

            var btnRow = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 12, 0, 0) };
            
            btnTimerToggle = new Button
            {
                Content = "Start",
                Width = 70,
                Height = 28,
                Background = new SolidColorBrush(Color.FromRgb(255, 159, 10)),
                Foreground = Brushes.Black,
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(4)
            };
            btnTimerToggle.Click += (s, e) => { e.Handled = true; ToggleTimer(); };

            var btnTimerReset = new Button
            {
                Content = "Reset",
                Width = 70,
                Height = 28,
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(4)
            };
            btnTimerReset.Click += (s, e) => { e.Handled = true; ResetTimer(); };

            var btnBack = new Button
            {
                Content = "🎵 Music",
                Width = 70,
                Height = 28,
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Foreground = Brushes.White,
                FontWeight = FontWeights.Bold,
                FontSize = 11,
                BorderThickness = new Thickness(0),
                Margin = new Thickness(4)
            };
            btnBack.Click += (s, e) => { e.Handled = true; SwitchState("media"); };

            btnRow.Children.Add(btnTimerToggle);
            btnRow.Children.Add(btnTimerReset);
            btnRow.Children.Add(btnBack);

            Grid.SetRow(btnRow, 1);
            expandedTimerGrid.Children.Add(btnRow);

            parent.Children.Add(expandedTimerGrid);
        }

        private void BuildExpandedTelemetryView(Grid parent)
        {
            expandedTelemetryGrid = new Grid { Visibility = Visibility.Collapsed, Margin = new Thickness(10, 14, 10, 14) };

            var colL = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            var colR = new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) };
            expandedTelemetryGrid.ColumnDefinitions.Add(colL);
            expandedTelemetryGrid.ColumnDefinitions.Add(colR);

            var leftStack = new StackPanel { Margin = new Thickness(0, 0, 8, 0) };
            txtCpuVal = new TextBlock { Text = "CPU Load: 18%", Foreground = new SolidColorBrush(Color.FromRgb(10, 132, 255)), FontSize = 11, FontWeight = FontWeights.SemiBold };
            barCpu = new ProgressBar { Height = 4, Value = 18, Maximum = 100, Foreground = new SolidColorBrush(Color.FromRgb(10, 132, 255)), Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), Margin = new Thickness(0, 4, 0, 8), BorderThickness = new Thickness(0) };

            txtRamVal = new TextBlock { Text = "RAM Used: 42%", Foreground = new SolidColorBrush(Color.FromRgb(191, 90, 242)), FontSize = 11, FontWeight = FontWeights.SemiBold };
            barRam = new ProgressBar { Height = 4, Value = 42, Maximum = 100, Foreground = new SolidColorBrush(Color.FromRgb(191, 90, 242)), Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), Margin = new Thickness(0, 4, 0, 8), BorderThickness = new Thickness(0) };

            leftStack.Children.Add(txtCpuVal);
            leftStack.Children.Add(barCpu);
            leftStack.Children.Add(txtRamVal);
            leftStack.Children.Add(barRam);
            Grid.SetColumn(leftStack, 0);
            expandedTelemetryGrid.Children.Add(leftStack);

            var rightStack = new StackPanel { Margin = new Thickness(8, 0, 0, 0) };
            txtBatteryVal = new TextBlock { Text = "Battery: 88% (Charging)", Foreground = new SolidColorBrush(Color.FromRgb(48, 209, 88)), FontSize = 11, FontWeight = FontWeights.SemiBold };
            barBattery = new ProgressBar { Height = 4, Value = 88, Maximum = 100, Foreground = new SolidColorBrush(Color.FromRgb(48, 209, 88)), Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)), Margin = new Thickness(0, 4, 0, 8), BorderThickness = new Thickness(0) };

            var btnBackMedia = new Button
            {
                Content = "← Back to Music",
                Height = 24,
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Foreground = Brushes.White,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                BorderThickness = new Thickness(0)
            };
            btnBackMedia.Click += (s, e) => { e.Handled = true; SwitchState("media"); };

            rightStack.Children.Add(txtBatteryVal);
            rightStack.Children.Add(barBattery);
            rightStack.Children.Add(btnBackMedia);
            Grid.SetColumn(rightStack, 1);
            expandedTelemetryGrid.Children.Add(rightStack);

            parent.Children.Add(expandedTelemetryGrid);
        }

        private void BuildHudAlertView(Grid parent)
        {
            hudAlertGrid = new Grid { Visibility = Visibility.Collapsed, VerticalAlignment = VerticalAlignment.Center };

            var row1 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            var row2 = new RowDefinition { Height = new GridLength(1, GridUnitType.Auto) };
            hudAlertGrid.RowDefinitions.Add(row1);
            hudAlertGrid.RowDefinitions.Add(row2);

            var header = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
            txtHudTitle = new TextBlock { Text = "⚡ 65W Fast Charging", Foreground = Brushes.White, FontSize = 12, FontWeight = FontWeights.Bold, Margin = new Thickness(0, 0, 6, 0) };
            txtHudSub = new TextBlock { Text = "88% Power Connected", Foreground = Brushes.LightGray, FontSize = 11 };
            header.Children.Add(txtHudTitle);
            header.Children.Add(txtHudSub);
            Grid.SetRow(header, 0);
            hudAlertGrid.Children.Add(header);

            hudBar = new ProgressBar
            {
                Height = 4,
                Value = 88,
                Maximum = 100,
                Foreground = new SolidColorBrush(Color.FromRgb(48, 209, 88)),
                Background = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)),
                Margin = new Thickness(20, 6, 20, 0),
                BorderThickness = new Thickness(0)
            };
            Grid.SetRow(hudBar, 1);
            hudAlertGrid.Children.Add(hudBar);

            parent.Children.Add(hudAlertGrid);
        }

        private Button CreateIconBtn(string text, double fontSize)
        {
            var btn = new Button
            {
                Content = text,
                Width = 32,
                Height = 32,
                FontSize = fontSize,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(20, 255, 255, 255)),
                BorderThickness = new Thickness(0),
                Margin = new Thickness(6, 0, 6, 0),
                Cursor = Cursors.Hand
            };
            return btn;
        }

        private Button CreateActivityChip(string text, string targetState)
        {
            var btn = new Button
            {
                Content = text,
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brushes.White,
                Background = new SolidColorBrush(Color.FromArgb(30, 255, 255, 255)),
                BorderThickness = new Thickness(0),
                Padding = new Thickness(6, 3, 6, 3),
                Margin = new Thickness(3, 0, 3, 0),
                Cursor = Cursors.Hand
            };
            btn.Click += (s, e) =>
            {
                e.Handled = true;
                if (targetState == "charging") TriggerHud("⚡ 65W Fast Charging", "Battery Level 88%", 88, Color.FromRgb(48, 209, 88));
                else if (targetState == "airpods") TriggerHud("🎧 AirPods Pro Connected", "L: 95% • R: 92% • Case: 100%", 95, Color.FromRgb(10, 132, 255));
                else SwitchState(targetState);
            };
            return btn;
        }

        private void InitTimers()
        {
            try
            {
                cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                cpuCounter.NextValue();
            }
            catch { }

            // Animation Timer for Audio Frequency Bars (60fps)
            animTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
            animTimer.Tick += (s, e) =>
            {
                phase += 0.15;
                if (audioBarsCompact != null && isMediaPlaying)
                {
                    for (int i = 0; i < audioBarsCompact.Length; i++)
                    {
                        double h = 4 + (Math.Sin(phase + i * 0.9) * 0.5 + 0.5) * 12;
                        audioBarsCompact[i].Height = h;
                    }
                }
                if (audioBarsExpanded != null && isMediaPlaying)
                {
                    for (int i = 0; i < audioBarsExpanded.Length; i++)
                    {
                        double h = 4 + (Math.Sin(phase * 1.3 + i * 0.7) * 0.5 + 0.5) * 24;
                        audioBarsExpanded[i].Height = h;
                    }
                }
            };
            animTimer.Start();

            // Clock Timer (1s)
            clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            clockTimer.Tick += (s, e) =>
            {
                txtCompactClock.Text = DateTime.Now.ToString("HH:mm");

                if (isMediaPlaying)
                {
                    mediaCurrentSec = (mediaCurrentSec + 1) % mediaTotalSec;
                    int m = mediaCurrentSec / 60;
                    int sec = mediaCurrentSec % 60;
                    txtTimeCurrent.Text = string.Format("{0}:{1:D2}", m, sec);
                    mediaProgressBar.Value = ((double)mediaCurrentSec / mediaTotalSec) * 100;
                }

                if (timerRunning && timerSeconds > 0)
                {
                    timerSeconds--;
                    int m = timerSeconds / 60;
                    int sec = timerSeconds % 60;
                    txtTimerDigits.Text = string.Format("{0:D2}:{1:D2}", m, sec);
                    if (timerSeconds == 0)
                    {
                        timerRunning = false;
                        btnTimerToggle.Content = "Start";
                        System.Media.SystemSounds.Exclamation.Play();
                        TriggerHud("⏱️ Timer Finished", "Focus sprint complete!", 100, Color.FromRgb(255, 159, 10));
                    }
                }

                if (currentState == "telemetry")
                {
                    try
                    {
                        float cpu = cpuCounter != null ? cpuCounter.NextValue() : (float)(rng.Next(15, 45));
                        txtCpuVal.Text = string.Format("CPU Load: {0:F0}%", cpu);
                        barCpu.Value = cpu;
                    }
                    catch { }
                }
            };
            clockTimer.Start();
        }

        private void InitTray()
        {
            try
            {
                notifyIcon = new System.Windows.Forms.NotifyIcon();
                notifyIcon.Icon = System.Drawing.SystemIcons.Application;
                notifyIcon.Text = "Dynamic Notch Windows";
                notifyIcon.Visible = true;

                var menu = new System.Windows.Forms.ContextMenuStrip();
                menu.Items.Add("🏝️ Show / Expand Notch", null, (s, e) => SwitchState("media"));
                menu.Items.Add("⏱️ Timer", null, (s, e) => SwitchState("timer"));
                menu.Items.Add("📊 System Telemetry", null, (s, e) => SwitchState("telemetry"));
                menu.Items.Add("⚡ 65W Fast Charging Alert", null, (s, e) => TriggerHud("⚡ 65W Fast Charging", "Battery Level 88%", 88, Color.FromRgb(48, 209, 88)));
                menu.Items.Add("-");
                menu.Items.Add("❌ Exit Dynamic Notch", null, (s, e) => Application.Current.Shutdown());

                notifyIcon.ContextMenuStrip = menu;
                notifyIcon.DoubleClick += (s, e) => SwitchState(currentState == "idle" ? "media" : "idle");
            }
            catch { }
        }

        private void OnIslandClick(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource is Button || e.OriginalSource is TextBlock && ((TextBlock)e.OriginalSource).Parent is Button) return;

            if (currentState == "idle") SwitchState("media");
            else SwitchState("idle");
        }

        private void OnIslandMouseMove(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed && currentState == "idle")
            {
                var pos = e.GetPosition(this);
                if (pos.Y > 30)
                {
                    SwitchState("media");
                }
            }
        }

        private void SwitchState(string newState)
        {
            currentState = newState;

            compactGrid.Visibility = Visibility.Collapsed;
            expandedMediaGrid.Visibility = Visibility.Collapsed;
            expandedTimerGrid.Visibility = Visibility.Collapsed;
            expandedTelemetryGrid.Visibility = Visibility.Collapsed;
            hudAlertGrid.Visibility = Visibility.Collapsed;

            double targetWidth = 210;
            double targetHeight = 36;
            double targetRadius = 18;

            if (newState == "idle")
            {
                targetWidth = 210;
                targetHeight = 36;
                targetRadius = 18;
                compactGrid.Visibility = Visibility.Visible;
            }
            else if (newState == "media")
            {
                targetWidth = 460;
                targetHeight = 175;
                targetRadius = 28;
                expandedMediaGrid.Visibility = Visibility.Visible;
            }
            else if (newState == "timer")
            {
                targetWidth = 420;
                targetHeight = 160;
                targetRadius = 26;
                expandedTimerGrid.Visibility = Visibility.Visible;
            }
            else if (newState == "telemetry")
            {
                targetWidth = 440;
                targetHeight = 140;
                targetRadius = 24;
                expandedTelemetryGrid.Visibility = Visibility.Visible;
            }
            else if (newState == "alert")
            {
                targetWidth = 340;
                targetHeight = 56;
                targetRadius = 24;
                hudAlertGrid.Visibility = Visibility.Visible;
            }

            var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
            var animW = new DoubleAnimation(islandBorder.Width, targetWidth, TimeSpan.FromMilliseconds(350)) { EasingFunction = ease };
            var animH = new DoubleAnimation(islandBorder.Height, targetHeight, TimeSpan.FromMilliseconds(350)) { EasingFunction = ease };

            islandBorder.BeginAnimation(Border.WidthProperty, animW);
            islandBorder.BeginAnimation(Border.HeightProperty, animH);
            islandBorder.CornerRadius = new CornerRadius(targetRadius);

            try { System.Media.SystemSounds.Beep.Play(); } catch { }
        }

        public void TriggerHud(string title, string sub, double progress, Color color)
        {
            txtHudTitle.Text = title;
            txtHudSub.Text = sub;
            hudBar.Value = progress;
            hudBar.Foreground = new SolidColorBrush(color);

            SwitchState("alert");

            if (hudDismissTimer != null) hudDismissTimer.Stop();
            hudDismissTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
            hudDismissTimer.Tick += (s, e) =>
            {
                hudDismissTimer.Stop();
                SwitchState("idle");
            };
            hudDismissTimer.Start();
        }

        private void TogglePlayPause()
        {
            isMediaPlaying = !isMediaPlaying;
            btnPlayPause.Content = isMediaPlaying ? "⏸" : "▶";
        }

        private void NextTrack()
        {
            txtTrackTitle.Text = "Starboy";
            txtTrackArtist.Text = "The Weeknd ft. Daft Punk";
            mediaCurrentSec = 0;
        }

        private void PrevTrack()
        {
            txtTrackTitle.Text = "Midnight City";
            txtTrackArtist.Text = "M83 — Hurry Up, We're Dreaming";
            mediaCurrentSec = 0;
        }

        private void ToggleTimer()
        {
            timerRunning = !timerRunning;
            btnTimerToggle.Content = timerRunning ? "Pause" : "Start";
        }

        private void ResetTimer()
        {
            timerRunning = false;
            timerSeconds = 300;
            txtTimerDigits.Text = "05:00";
            btnTimerToggle.Content = "Start";
        }

        protected override void OnClosed(EventArgs e)
        {
            if (notifyIcon != null)
            {
                notifyIcon.Visible = false;
                notifyIcon.Dispose();
            }
            base.OnClosed(e);
        }
    }
}
