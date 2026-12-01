using Point = System.Windows.Point;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using CustomShell.Services;

namespace CustomShell;

public partial class TopBarWindow : Window
{
    private readonly SystemStatusService _status = new();
    private readonly MediaSessionService _media = new();
    private readonly DispatcherTimer _clockTimer = new();
    private readonly DispatcherTimer _systemTimer = new();
    private readonly DispatcherTimer _mediaRefreshDebounceTimer = new();
    private readonly DispatcherTimer _autoHideTimer = new();
    private DateTime? _pointerOutsideSince;
    private bool _topBarHidden;

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X; public int Y; }

    [DllImport("user32.dll")]
    private static extern bool GetCursorPos(out NativePoint point);
    private bool _refreshingMediaIsland;
    private MediaPopupWindow? _mediaPopup;
    private ControlCenterWindow? _controlCenter;
    private CalendarWindow? _calendar;
    private SettingsWindow? _settings;
    private MissionControlWindow? _missionControl;
    private Func<LauncherWindow>? _getLauncher;

    public TopBarWindow()
    {
        ShellDiagnostics.Write("TopBar: constructor entered");
        InitializeComponent();
        ShellDiagnostics.Write("TopBar: XAML initialized");

        _clockTimer.Interval = TimeSpan.FromSeconds(1);
        _clockTimer.Tick += (_, _) => UpdateClock();

        _systemTimer.Interval = TimeSpan.FromSeconds(15);
        _systemTimer.Tick += (_, _) => UpdateSystemStatus();

        _mediaRefreshDebounceTimer.Interval = TimeSpan.FromMilliseconds(300);
        _mediaRefreshDebounceTimer.Tick += MediaRefreshDebounceTimer_Tick;
        _autoHideTimer.Interval = TimeSpan.FromMilliseconds(180);
        _autoHideTimer.Tick += AutoHideTimer_Tick;
        _media.SnapshotInvalidated += Media_SnapshotInvalidated;
    }

    public void SetLauncher(Func<LauncherWindow> getLauncher) => _getLauncher = getLauncher;

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        AcrylicBackdropService.Apply(this);
        ShellDiagnostics.Write("TopBar: Loaded event entered");
        WindowAnimationService.PopIn(this, 0.99, 220);
        ShellDiagnostics.Write("TopBar: entrance animation configured");
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(1180, Math.Max(760, workArea.Width - 40));
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Top + 10;
        ShellDiagnostics.Write("TopBar: positioned on work area");
        UpdateClock();
        ShellDiagnostics.Write("TopBar: clock updated");
        _clockTimer.Start();
        ShellSettingsService.SettingsChanged += SettingsChanged;
        UpdateStatusVisibility();
        ApplyAppearance();
        UpdateTopBarAutoHide();
        _ = StartMediaMonitoringAsync();
        ShellDiagnostics.Write("TopBar: Loaded event completed");
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _clockTimer.Stop();
        _systemTimer.Stop();
        _mediaRefreshDebounceTimer.Stop();
        _autoHideTimer.Stop();
        _media.SnapshotInvalidated -= Media_SnapshotInvalidated;
        _media.StopMonitoring();
        _mediaPopup?.Close();
        _controlCenter?.Close();
        _calendar?.Close();
        _settings?.Close();
        _missionControl?.Close();
        ShellSettingsService.SettingsChanged -= SettingsChanged;
    }

    private async Task StartMediaMonitoringAsync()
    {
        try
        {
            await _media.StartMonitoringAsync();
            await RefreshMediaIslandAsync();
        }
        catch
        {
            MediaTrackText.Text = "Media unavailable";
            MediaTrackText.ToolTip = "Windows media controls are unavailable";
            MediaPlayButton.IsEnabled = false;
        }
    }

    private void Media_SnapshotInvalidated(object? sender, EventArgs e)
    {
        if (!IsLoaded || Dispatcher.HasShutdownStarted || Dispatcher.HasShutdownFinished)
            return;

        if (!Dispatcher.CheckAccess())
        {
            _ = Dispatcher.BeginInvoke(new Action(ScheduleMediaIslandRefresh));
            return;
        }

        ScheduleMediaIslandRefresh();
    }

    private void ScheduleMediaIslandRefresh()
    {
        _mediaRefreshDebounceTimer.Stop();
        _mediaRefreshDebounceTimer.Start();
    }

    private async void MediaRefreshDebounceTimer_Tick(object? sender, EventArgs e)
    {
        _mediaRefreshDebounceTimer.Stop();
        await RefreshMediaIslandAsync();
    }

    private async Task RefreshMediaIslandAsync()
    {
        if (_refreshingMediaIsland || !IsLoaded)
            return;

        _refreshingMediaIsland = true;
        try
        {
            var snapshot = await _media.GetCurrentSnapshotAsync();
            if (!IsLoaded)
                return;

            var label = MediaIslandTextFormatter.Format(snapshot);
            MediaTrackText.Text = label;
            MediaTrackText.ToolTip = label;
            MediaOpenButton.ToolTip = snapshot is null
                ? "Nothing playing · Open media controls"
                : $"{label} · {(snapshot.IsPlaying ? "Playing" : "Paused")} · Open media controls";

            MediaPlayGlyph.Text = snapshot?.IsPlaying == true ? "Ⅱ" : "▶";
            MediaPlayButton.IsEnabled = snapshot is not null;
        }
        catch
        {
            MediaTrackText.Text = "Media unavailable";
            MediaTrackText.ToolTip = "Windows media controls are unavailable";
            MediaPlayButton.IsEnabled = false;
        }
        finally
        {
            _refreshingMediaIsland = false;
        }
    }

    private async void MediaPlayPause_Click(object sender, RoutedEventArgs e)
    {
        if (!MediaPlayButton.IsEnabled)
            return;

        await _media.TogglePlaybackAsync();
        await RefreshMediaIslandAsync();
    }

    private void UpdateClock()
    {
        var now = DateTime.Now;
        ClockText.Text = now.ToString("h:mm tt");
        DateText.Text = now.ToString("ddd, MMM d");
    }

    private void UpdateSystemStatus()
    {
        var cpu = _status.GetCpuUsagePercent();
        CpuText.Text = cpu is int cpuLoad ? $"CPU {cpuLoad}%" : "CPU --";

        var battery = _status.GetBattery();
        BatteryText.Text = battery.BatteryPercent is int percent
            ? $"Power {percent}%{(battery.OnAcPower ? " · AC" : string.Empty)}"
            : battery.OnAcPower ? "AC power" : "Power --";

        var memory = _status.GetMemoryLoadPercent();
        MemoryText.Text = memory is int load ? $"RAM {load}%" : "RAM --";
    }

    private void SettingsChanged(object? sender, EventArgs e)
    {
        UpdateStatusVisibility();
        ApplyAppearance();
        UpdateTopBarAutoHide();
    }

    private void UpdateTopBarAutoHide()
    {
        if (ShellSettingsService.Current.AutoHideTopBar)
        {
            _autoHideTimer.Start();
        }
        else
        {
            _autoHideTimer.Stop();
            _pointerOutsideSince = null;
            RevealTopBar();
        }
    }

    private void AutoHideTimer_Tick(object? sender, EventArgs e)
    {
        if (!ShellSettingsService.Current.AutoHideTopBar || !GetCursorPos(out var cursor))
            return;

        var workArea = SystemParameters.WorkArea;
        if (cursor.Y <= workArea.Top + 3)
        {
            RevealTopBar();
            _pointerOutsideSince = null;
            return;
        }

        if (_topBarHidden)
            return;

        var pointerOverBar = cursor.X >= Left && cursor.X <= Left + Width &&
            cursor.Y >= Top && cursor.Y <= Top + Height;
        var panelOpen = (_mediaPopup?.IsVisible ?? false) || (_controlCenter?.IsVisible ?? false) ||
            (_calendar?.IsVisible ?? false) || (_settings?.IsVisible ?? false) ||
            (_missionControl?.IsVisible ?? false);

        if (pointerOverBar || panelOpen)
        {
            _pointerOutsideSince = null;
            return;
        }

        _pointerOutsideSince ??= DateTime.UtcNow;
        if (DateTime.UtcNow - _pointerOutsideSince.Value >= TimeSpan.FromMilliseconds(850))
            HideTopBar();
    }

    private void HideTopBar()
    {
        if (_topBarHidden) return;
        var workArea = SystemParameters.WorkArea;
        Top = workArea.Top - Height + 4;
        _topBarHidden = true;
    }

    private void RevealTopBar()
    {
        if (!_topBarHidden) return;
        Top = SystemParameters.WorkArea.Top + 10;
        _topBarHidden = false;
    }

    private void ApplyAppearance()
    {
        var settings = ShellSettingsService.Current;
        var scale = Math.Clamp(settings.TopBarScale, 0.8, 1.25);
        TopBarSurface.RenderTransformOrigin = new Point(0.5, 0.5);
        TopBarSurface.RenderTransform = new System.Windows.Media.ScaleTransform(scale, scale);
        TopBarSurface.Opacity = settings.TopBarOpacity;
        try { TopBarSurface.BorderBrush = new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)System.Windows.Media.ColorConverter.ConvertFromString(settings.AccentColor)); } catch { }
        VisualScaleService.ApplyTextScale(TopBarSurface, settings.FontScale);
        MediaIslandSurface.Visibility = settings.ShowMediaIsland ? Visibility.Visible : Visibility.Collapsed;
        ClockSurface.Visibility = settings.ShowClock ? Visibility.Visible : Visibility.Collapsed;
        DateText.Visibility = settings.ShowDate ? Visibility.Visible : Visibility.Collapsed;
        BrandingSurface.Visibility = settings.ShowBranding ? Visibility.Visible : Visibility.Collapsed;
        SearchSurface.Visibility = settings.ShowSearch ? Visibility.Visible : Visibility.Collapsed;
        NotificationsButton.Visibility = settings.ShowNotificationsButton ? Visibility.Visible : Visibility.Collapsed;
        ControlCenterButton.Visibility = settings.ShowControlCenterButton ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateStatusVisibility()
    {
        var enabled = ShellSettingsService.Current.ShowSystemStatus;
        CpuText.Visibility = enabled && ShellSettingsService.Current.ShowCpu ? Visibility.Visible : Visibility.Collapsed;
        MemoryText.Visibility = enabled && ShellSettingsService.Current.ShowMemory ? Visibility.Visible : Visibility.Collapsed;
        BatteryText.Visibility = enabled && ShellSettingsService.Current.ShowBattery ? Visibility.Visible : Visibility.Collapsed;

        if (!IsLoaded)
            return;

        if (enabled)
        {
            UpdateSystemStatus();
            _systemTimer.Start();
        }
        else
        {
            _systemTimer.Stop();
        }
    }

    public void ToggleMissionControlPanel() =>
        (_missionControl ??= new MissionControlWindow()).Present();

    private void OpenMissionControl_Click(object sender, RoutedEventArgs e) => ToggleMissionControlPanel();

    private void OpenPreferences_Click(object sender, RoutedEventArgs e) =>
        (_settings ??= new SettingsWindow()).Present();

    public void ToggleMediaPanel()
    {
        var panel = _mediaPopup ??= new MediaPopupWindow(_media);
        if (panel.IsVisible)
            panel.Hide();
        else
            panel.Present();
    }

    public void ToggleControlCenterPanel()
    {
        var panel = _controlCenter ??= new ControlCenterWindow();
        if (panel.IsVisible)
            panel.Hide();
        else
            panel.Present();
    }

    private void OpenLauncher_Click(object sender, RoutedEventArgs e) => _getLauncher?.Invoke().Present();

    private void ToggleMedia_Click(object sender, RoutedEventArgs e) => ToggleMediaPanel();

    private void OpenNotifications_Click(object sender, RoutedEventArgs e)
    {
        DesktopNavigationService.OpenNotifications();
    }

    private void ToggleCalendar_Click(object sender, RoutedEventArgs e) =>
        (_calendar ??= new CalendarWindow()).Present();

    private void ToggleControlCenter_Click(object sender, RoutedEventArgs e) => ToggleControlCenterPanel();
}
