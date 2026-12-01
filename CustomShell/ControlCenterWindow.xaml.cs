using MessageBox = System.Windows.MessageBox;
using Application = System.Windows.Application;
using System.Diagnostics;
using System.Windows;
using CustomShell.Services;

namespace CustomShell;

public partial class ControlCenterWindow : Window
{
    private readonly WindowCatalogService _windows = new();
    private readonly WindowLayoutService _layouts = new();
    private MissionControlWindow? _missionControl;
    private SystemMetricsWindow? _systemMetrics;
    private SettingsWindow? _settings;

    public ControlCenterWindow()
    {
        InitializeComponent();
    }

    public void Present()
    {
        var shouldAnimate = !IsVisible;
        if (shouldAnimate)
            Show();
        if (shouldAnimate)
            WindowAnimationService.PopIn(this);
        Activate();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        AcrylicBackdropService.Apply(this);
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Right - Width - 12;
        Top = workArea.Top + 54;
    }

    private void Close_Click(object sender, RoutedEventArgs e) => Hide();

    private void OpenSettings(string uri)
    {
        try
        {
            Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true });
            Hide();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, $"Windows Settings couldn't open.\n\n{ex.Message}",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void Network_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:network-wifi");
    private void Bluetooth_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:bluetooth");
    private void Sound_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:sound");
    private void Display_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:display");
    private void Notifications_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.OpenNotifications();
    }
    private void Power_Click(object sender, RoutedEventArgs e) => OpenSettings("ms-settings:powersleep");

    private void TwoColumns_Click(object sender, RoutedEventArgs e) => ApplyLayout(2);
    private void ThreeColumns_Click(object sender, RoutedEventArgs e) => ApplyLayout(3);
    private void SnapLeft_Click(object sender, RoutedEventArgs e) => _layouts.SnapFirstLeft(_windows.GetVisibleWindows());
    private void SnapRight_Click(object sender, RoutedEventArgs e) => _layouts.SnapFirstRight(_windows.GetVisibleWindows());

    private void MissionControl_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        (_missionControl ??= new MissionControlWindow()).Present();
    }

    private void TaskView_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.OpenTaskView();
    }

    private void ClipboardHistory_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.OpenClipboardHistory();
    }

    private void Widgets_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.OpenWidgets();
    }

    private void SystemMonitor_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        (_systemMetrics ??= new SystemMetricsWindow()).Present();
    }

    private void Preferences_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        (_settings ??= new SettingsWindow()).Present();
    }

    private void ApplyLayout(int columns)
    {
        var windows = _windows.GetVisibleWindows().Take(6).ToArray();
        _layouts.TileColumns(windows, columns);
        Hide();
    }

    private void PreviousDesktop_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.Previous();
    }

    private void NewDesktop_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.Create();
    }

    private void NextDesktop_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.Next();
    }

    private void QuickSettings_Click(object sender, RoutedEventArgs e)
    {
        Hide();
        DesktopNavigationService.OpenQuickSettings();
    }

    protected override void OnClosed(EventArgs e)
    {
        _missionControl?.Close();
        _systemMetrics?.Close();
        _settings?.Close();
        base.OnClosed(e);
    }

    private void Exit_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this,
            "Close Custom Shell? Your normal Windows taskbar and Explorer will remain available.",
            "Exit Custom Shell",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (answer == MessageBoxResult.Yes)
            Application.Current.Shutdown();
    }
}
