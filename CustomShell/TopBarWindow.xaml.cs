using System.Windows;
using System.Windows.Threading;
using CustomShell.Services;

namespace CustomShell;

public partial class TopBarWindow : Window
{
    private readonly SystemStatusService _status = new();
    private readonly DispatcherTimer _clockTimer = new();
    private readonly DispatcherTimer _systemTimer = new();
    private readonly MediaPopupWindow _mediaPopup = new();
    private readonly ControlCenterWindow _controlCenter = new();
    private readonly CalendarWindow _calendar = new();
    private readonly SettingsWindow _settings = new();
    private readonly MissionControlWindow _missionControl = new();
    private LauncherWindow? _launcher;

    public TopBarWindow(AppCatalogService catalog)
    {
        ShellDiagnostics.Write("TopBar: constructor entered");
        InitializeComponent();
        ShellDiagnostics.Write("TopBar: XAML initialized");

        _clockTimer.Interval = TimeSpan.FromSeconds(1);
        _clockTimer.Tick += (_, _) => UpdateClock();

        _systemTimer.Interval = TimeSpan.FromSeconds(15);
        _systemTimer.Tick += (_, _) => UpdateSystemStatus();
    }

    public void SetLauncher(LauncherWindow launcher) => _launcher = launcher;

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        ShellDiagnostics.Write("TopBar: Loaded event entered");
        WindowAnimationService.PopIn(this, 0.99, 220);
        ShellDiagnostics.Write("TopBar: entrance animation configured");
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left;
        Top = workArea.Top;
        Width = workArea.Width;
        ShellDiagnostics.Write("TopBar: positioned on work area");
        UpdateClock();
        ShellDiagnostics.Write("TopBar: clock updated");
        UpdateSystemStatus();
        ShellDiagnostics.Write("TopBar: system status updated");
        _clockTimer.Start();
        _systemTimer.Start();
        ShellSettingsService.SettingsChanged += SettingsChanged;
        UpdateStatusVisibility();
        ShellDiagnostics.Write("TopBar: Loaded event completed");
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _clockTimer.Stop();
        _systemTimer.Stop();
        _mediaPopup.Close();
        _controlCenter.Close();
        _calendar.Close();
        _settings.Close();
        _missionControl.Close();
        ShellSettingsService.SettingsChanged -= SettingsChanged;
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("h:mm tt");
        DateText.Text = now.ToString("ddd, MMM d");
    }

    private void UpdateSystemStatus()
    {
        ShellDiagnostics.Write("TopBar: system status sampling started");
        var cpu = _status.GetCpuUsagePercent();
        ShellDiagnostics.Write("TopBar: CPU sample returned");
        CpuText.Text = cpu is int cpuLoad ? $"CPU {cpuLoad}%" : "CPU --";

        var battery = _status.GetBattery();
        ShellDiagnostics.Write("TopBar: battery sample returned");
        BatteryText.Text = battery.BatteryPercent is int percent
            ? $"Power {percent}%{(battery.OnAcPower ? " · AC" : string.Empty)}"
            : battery.OnAcPower ? "AC power" : "Power --";

        var memory = _status.GetMemoryLoadPercent();
        ShellDiagnostics.Write("TopBar: memory sample returned");
        MemoryText.Text = memory is int load ? $"RAM {load}%" : "RAM --";
        ShellDiagnostics.Write("TopBar: system status sampling completed");
    }

    private void SettingsChanged(object? sender, EventArgs e) => UpdateStatusVisibility();

    private void UpdateStatusVisibility()
    {
        var visible = ShellSettingsService.Current.ShowSystemStatus ? Visibility.Visible : Visibility.Collapsed;
        CpuText.Visibility = visible;
        MemoryText.Visibility = visible;
        BatteryText.Visibility = visible;
    }

    public void ToggleMissionControlPanel() => _missionControl.Present();

    private void OpenMissionControl_Click(object sender, RoutedEventArgs e) => ToggleMissionControlPanel();

    private void OpenPreferences_Click(object sender, RoutedEventArgs e) => _settings.Present();

    public void ToggleMediaPanel()
    {
        if (_mediaPopup.IsVisible)
            _mediaPopup.Hide();
        else
            _mediaPopup.Present();
    }

    public void ToggleControlCenterPanel()
    {
        if (_controlCenter.IsVisible)
            _controlCenter.Hide();
        else
            _controlCenter.Present();
    }

    private void OpenLauncher_Click(object sender, RoutedEventArgs e) => _launcher?.Present();

    private void ToggleMedia_Click(object sender, RoutedEventArgs e) => ToggleMediaPanel();

    private void OpenNotifications_Click(object sender, RoutedEventArgs e)
    {
        DesktopNavigationService.OpenNotifications();
    }

    private void ToggleCalendar_Click(object sender, RoutedEventArgs e) => _calendar.Present();

    private void ToggleControlCenter_Click(object sender, RoutedEventArgs e) => ToggleControlCenterPanel();
}
