using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace NetworkSpeedWpf
{
    public partial class MainWindow : Window
    {
        private const double timerUpdate = 1000;
        private NetworkInterface[] nicArr;
        private DispatcherTimer timer;
        private long TotalBytesReceived = 0;
        private long TotalBytesSent = 0;
        private long MaxSpeedDownload = 0;
        private long MaxSpeedUpload = 0;
        private NetworkInterface SelectedNetworkInterface = null;
        private bool dragging = false;
        private Point dragCursorPoint;
        private Point dragWindowPoint;

        public MainWindow()
        {
            InitializeComponent();
            ShowInTaskbar = false;
            this.MouseLeftButtonDown += MainWindow_MouseLeftButtonDown;
            this.MouseMove += MainWindow_MouseMove;
            this.MouseLeftButtonUp += MainWindow_MouseLeftButtonUp;
            Loaded += MainWindow_Load;
            Activated += MainWindow_Activated;
            Deactivated += MainWindow_Deactivated;
            LostFocus += MainWindow_LostFocus;
        }

        private void MainWindow_Activated(object sender, EventArgs e)
        {
            Topmost = true;
            //Show();
            //Activate();
        }

        private void MainWindow_Deactivated(object sender, EventArgs e)
        {
            Topmost = true;
            //Show();
            //Activate();
        }

        private void MainWindow_LostFocus(object sender, RoutedEventArgs e)
        {
            Topmost = true;
            //Show();
            //Activate();
        }

        private void MainWindow_Load(object sender, RoutedEventArgs e)
        {
            Topmost = true;
            PositionWindowAtTaskbarCenter();
            InitializeTimer();
        }

        private void PositionWindowAtTaskbarCenter()
        {
            var screen = GetPrimaryScreen();
            double screenWidth = screen.WorkingArea.Width;
            double screenHeight = screen.WorkingArea.Height;
            double windowWidth = this.Width;
            double windowHeight = this.Height;
            double taskbarHeight = screen.Bounds.Height - screen.WorkingArea.Height;
            this.Left = (screenWidth - windowWidth) / 2;
            this.Top = screenHeight - windowHeight + taskbarHeight;
        }

        private ScreenInfo GetPrimaryScreen()
        {
            var bounds = SystemParameters.WorkArea;
            var screenBounds = new Rect(0, 0, SystemParameters.PrimaryScreenWidth, SystemParameters.PrimaryScreenHeight);
            var workingArea = bounds;
            return new ScreenInfo { Bounds = screenBounds, WorkingArea = workingArea };
        }

        private class ScreenInfo
        {
            public Rect Bounds { get; set; }
            public Rect WorkingArea { get; set; }
        }

        private string ConvertByteSpeed(long bytes, string suffix, int unit = 1000)
        {
            if (bytes < unit) { return $"{bytes} B/s"; }
            var exp = (int)(Math.Log(bytes) / Math.Log(unit));
            return $"{bytes / Math.Pow(unit, exp):F1} {("KMGTP")[exp - 1]}{suffix}";
        }

        private async Task InitializeNetworkInterface()
        {
            await Task.Run(() =>
            {
                nicArr = NetworkInterface.GetAllNetworkInterfaces();
                List<string> goodAdapters = new List<string>();
                foreach (NetworkInterface nicnac in nicArr)
                {
                    if (nicnac.SupportsMulticast && nicnac.GetIPv4Statistics().UnicastPacketsReceived >= 1 && nicnac.OperationalStatus.ToString() == "Up")
                    {
                        string nicName = nicnac.Name + " @ " + ConvertByteSpeed(nicnac.Speed, "b/s");
                        goodAdapters.Add(nicName);
                    }
                }
                Dispatcher.Invoke(() =>
                {
                    cmbInterface.Items.Clear();
                    foreach (string gadpt in goodAdapters)
                    {
                        cmbInterface.Items.Add(gadpt);
                    }
                    if (cmbInterface.Items.Count > 0)
                        cmbInterface.SelectedIndex = 0;
                });
            });
        }

        private void InitializeTimer()
        {
            timer = new DispatcherTimer();
            timer.Interval = TimeSpan.FromMilliseconds(timerUpdate);
            timer.Tick += Timer_Tick;
            timer.Start();
        }

        private async Task UpdateNetworkInterface()
        {
            if (cmbInterface.Items.Count >= 1 && SelectedNetworkInterface != null)
            {
                await Task.Run(() =>
                {
                    IPv4InterfaceStatistics interfaceStats = SelectedNetworkInterface.GetIPv4Statistics();
                    long speedDownload = interfaceStats.BytesReceived - TotalBytesReceived;
                    TotalBytesReceived = interfaceStats.BytesReceived;
                    if (speedDownload > MaxSpeedDownload) MaxSpeedDownload = speedDownload;
                    long speedUpload = interfaceStats.BytesSent - TotalBytesSent;
                    TotalBytesSent = interfaceStats.BytesSent;
                    if (speedUpload > MaxSpeedUpload) MaxSpeedUpload = speedUpload;
                    Dispatcher.Invoke(() =>
                    {
                        lblCurrentDownload.Content = ConvertByteSpeed(speedDownload, "B/s", 1024);
                        lblCurrentUpload.Content = ConvertByteSpeed(speedUpload, "B/s", 1024);
                    });
                });
            }
        }

        private async void Timer_Tick(object sender, EventArgs e)
        {
            _ = InitializeNetworkInterface();
            _ = UpdateNetworkInterface();
        }

        private void cmbInterface_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (nicArr == null || cmbInterface.SelectedItem == null) return;
            foreach (NetworkInterface n in nicArr)
            {
                string adapterName = cmbInterface.SelectedItem.ToString().Split('@')[0].Trim();
                if (n.Name == adapterName)
                {
                    SelectedNetworkInterface = n;
                    break;
                }
            }
            if (SelectedNetworkInterface != null)
            {
                IPv4InterfaceStatistics interfaceStats = SelectedNetworkInterface.GetIPv4Statistics();
                TotalBytesReceived = interfaceStats.BytesReceived;
                TotalBytesSent = interfaceStats.BytesSent;
            }
        }

        private void MainWindow_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            dragging = true;
            dragCursorPoint = e.GetPosition(this);
            dragWindowPoint = new Point(Left, Top);
            this.CaptureMouse();
        }
        private void MainWindow_MouseMove(object sender, MouseEventArgs e)
        {
            if (dragging)
            {
                Point currentCursor = e.GetPosition(this);
                var diff = currentCursor - dragCursorPoint;
                Left = dragWindowPoint.X + diff.X;
                Top = dragWindowPoint.Y + diff.Y;
            }
        }
        private void MainWindow_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            dragging = false;
            this.ReleaseMouseCapture();
        }


        public void SetSelectedNetworkInterface(NetworkInterface nic)
        {
            SelectedNetworkInterface = nic;
            if (SelectedNetworkInterface != null)
            {
                var interfaceStats = SelectedNetworkInterface.GetIPv4Statistics();
                TotalBytesReceived = interfaceStats.BytesReceived;
                TotalBytesSent = interfaceStats.BytesSent;
            }
        }
    }
}
