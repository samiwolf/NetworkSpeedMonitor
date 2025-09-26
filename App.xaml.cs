using System;
using System.Windows;
using System.Windows.Forms; // Add reference to System.Windows.Forms
using System.Drawing;
using System.Net.NetworkInformation;
using System.Collections.Generic;

namespace NetworkSpeedWpf
{
    public partial class App : System.Windows.Application
    {
        private NotifyIcon _notifyIcon;
        private bool _isExit;
        private ToolStripComboBox _adapterComboBox;
        private List<NetworkInterface> _nicArr;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = SystemIcons.Application; // You can set a custom icon here
            _notifyIcon.Visible = true;
            _notifyIcon.Text = "Network Speed";
            _notifyIcon.DoubleClick += (s, args) => ShowMainWindow();

            var contextMenu = new ContextMenuStrip();
            _adapterComboBox = new ToolStripComboBox();
            _adapterComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _adapterComboBox.SelectedIndexChanged += AdapterComboBox_SelectedIndexChanged;
            PopulateNetworkAdapters();
            contextMenu.Items.Add(_adapterComboBox);
            contextMenu.Items.Add(new ToolStripSeparator());
            contextMenu.Items.Add("Show", null, (s, args) => ShowMainWindow());
            contextMenu.Items.Add("Exit", null, (s, args) => ExitApplication());
            _notifyIcon.ContextMenuStrip = contextMenu;

            // Hide MainWindow at startup
            if (Current.MainWindow == null)
            {
                Current.MainWindow = new MainWindow();
            }
            Current.MainWindow.Hide();
        }

        private void PopulateNetworkAdapters()
        {
            _nicArr = new List<NetworkInterface>(NetworkInterface.GetAllNetworkInterfaces());
            _adapterComboBox.Items.Clear();
            foreach (var nic in _nicArr)
            {
                if (nic.SupportsMulticast && nic.GetIPv4Statistics().UnicastPacketsReceived >= 1 && nic.OperationalStatus == OperationalStatus.Up)
                {
                    string nicName = nic.Name + " @ " + ConvertByteSpeed(nic.Speed, "b/s");
                    _adapterComboBox.Items.Add(nicName);
                }
            }
            if (_adapterComboBox.Items.Count > 0)
                _adapterComboBox.SelectedIndex = 0;
        }

        private void AdapterComboBox_SelectedIndexChanged(object sender, EventArgs e)
        {
            var selectedName = _adapterComboBox.SelectedItem?.ToString();
            if (selectedName == null) return;
            foreach (var nic in _nicArr)
            {
                string adapterName = selectedName.Split('@')[0].Trim();
                if (nic.Name == adapterName)
                {
                    // Set the selected adapter in MainWindow if open
                    var mainWindow = Current.MainWindow as MainWindow;
                    if (mainWindow != null)
                    {
                        mainWindow.SetSelectedNetworkInterface(nic);
                    }
                    break;
                }
            }
        }

        private string ConvertByteSpeed(long bytes, string suffix, int unit = 1000)
        {
            if (bytes < unit) { return $"{bytes} B/s"; }
            var exp = (int)(Math.Log(bytes) / Math.Log(unit));
            return $"{bytes / Math.Pow(unit, exp):F1} {("KMGTP")[exp - 1]}{suffix}";
        }

        private void ShowMainWindow()
        {
            var mainWindow = Current.MainWindow;
            if (mainWindow == null)
            {
                mainWindow = new MainWindow();
                Current.MainWindow = mainWindow;
            }
            mainWindow.Show();
            mainWindow.WindowState = WindowState.Normal;
            mainWindow.Activate();
        }

        private void ExitApplication()
        {
            _isExit = true;
            _notifyIcon.Dispose();
            Current.Shutdown();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _notifyIcon.Dispose();
            base.OnExit(e);
        }
    }
}
