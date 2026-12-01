using Application = System.Windows.Application;
using Button = System.Windows.Controls.Button;
using MenuItem = System.Windows.Controls.MenuItem;
using MessageBox = System.Windows.MessageBox;
using DragDropEffects = System.Windows.DragDropEffects;
using DataFormats = System.Windows.DataFormats;
using Point = System.Windows.Point;
using DragEventArgs = System.Windows.DragEventArgs;
using Color = System.Windows.Media.Color;
using ColorConverter = System.Windows.Media.ColorConverter;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using System.Windows.Interop;
using System.Windows.Media;
using CustomShell.Models;
using CustomShell.Services;

namespace CustomShell;

public partial class MainWindow : Window
{
    private const int MaxPinnedApps = 8;
    private readonly AppCatalogService _catalog = new();
    private readonly WindowCatalogService _windowCatalog = new();
    private readonly ObservableCollection<PinnedAppInfo> _pinnedApps = new();
    private readonly ObservableCollection<DesktopWindow> _runningWindows = new();
    private LauncherWindow? _launcher;
    private readonly TopBarWindow _topBar;
    private readonly DispatcherTimer _windowTimer = new();
    private readonly DispatcherTimer _windowEventDebounceTimer = new();
    private readonly WindowEventHookService _windowEvents = new();
    private readonly List<GlobalHotKeyService> _hotKeys = new();
    private readonly DispatcherTimer _previewCloseTimer = new();
    private readonly DispatcherTimer _autoHideTimer = new();
    private DockRevealWindow? _dockReveal;
    private TrayIconService? _trayIcon;
    private int _openDockContextMenus;
    private WindowPreviewWindow? _windowPreview;
    private PinnedAppInfo? _draggedPinnedApp;
    private Point _pinnedDragStart;
    private bool _ignoreNextPinnedClick;
    private bool _lastShowRunningApps = ShellSettingsService.Current.ShowRunningApps;
    private bool _lastAutoHideDock = ShellSettingsService.Current.AutoHideDock;
    private bool _lastShowTrayIcon = ShellSettingsService.Current.ShowTrayIcon;

    public MainWindow()
    {
        ShellDiagnostics.Write("MainWindow: constructor entered");
        InitializeComponent();
        MouseEnter += Dock_MouseEnter;
        MouseLeave += Dock_MouseLeave;
        ShellDiagnostics.Write("MainWindow: XAML initialized");

        ShellDiagnostics.Write("MainWindow: creating top bar");
        _topBar = new TopBarWindow();
        ShellDiagnostics.Write("MainWindow: top bar created");
        _topBar.SetLauncher(GetLauncher);

        PinnedApps.ItemsSource = _pinnedApps;
        RunningApps.ItemsSource = _runningWindows;
        ShellDiagnostics.Write("MainWindow: refreshing pinned app collection");
        RefreshPinnedApps();
        ShellDiagnostics.Write("MainWindow: pinned apps initialized");
        ShellSettingsService.SettingsChanged += SettingsChanged;

        _windowTimer.Interval = TimeSpan.FromSeconds(30);
        _windowTimer.Tick += (_, _) => RefreshRunningWindows();

        _windowEventDebounceTimer.Interval = TimeSpan.FromMilliseconds(250);
        _windowEventDebounceTimer.Tick += (_, _) =>
        {
            _windowEventDebounceTimer.Stop();
            RefreshRunningWindows();
        };
        _windowEvents.WindowsChanged += WindowEvents_WindowsChanged;

        _previewCloseTimer.Interval = TimeSpan.FromMilliseconds(320);
        _previewCloseTimer.Tick += (_, _) => CloseWindowPreview();

        _autoHideTimer.Interval = TimeSpan.FromMilliseconds(1100);
        _autoHideTimer.Tick += AutoHideTimer_Tick;

        // The launcher and Start Menu catalogue are created only when first requested.
        ShellDiagnostics.Write("MainWindow: constructor completed");
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        AcrylicBackdropService.Apply(this);
        ShellDiagnostics.Write("MainWindow: Loaded event entered");
        WindowAnimationService.PopIn(this, 0.98, 220);
        ShellDiagnostics.Write("MainWindow: entrance animation configured");
        ResizeDock();
        ApplyDockAppearance();
        ShellDiagnostics.Write("MainWindow: dock positioned");

        ShellDiagnostics.Write("MainWindow: showing top bar");
        _topBar.Show();
        UpdateTrayIcon();
        ShellDiagnostics.Write("MainWindow: top bar Show returned");
        UpdateWindowPolling();
        UpdateAutoHideDock();
        ShellDiagnostics.Write($"MainWindow: dock auto-hide {(ShellSettingsService.Current.AutoHideDock ? "enabled" : "disabled")}");

        var handle = new WindowInteropHelper(this).Handle;
        ShellDiagnostics.Write("MainWindow: registering global shortcuts");
        RegisterHotKey(handle, 0x51A7, 0x20, OpenLauncherWindow, "launcher");
        RegisterHotKey(handle, 0x51A8, 0x4D, _topBar.ToggleMediaPanel, "media panel");
        RegisterHotKey(handle, 0x51A9, 0x43, _topBar.ToggleControlCenterPanel, "control center");
        RegisterHotKey(handle, 0x51AA, 0x57, _topBar.ToggleMissionControlPanel, "mission control");
        ShellDiagnostics.Write("MainWindow: Loaded event completed");
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _windowTimer.Stop();
        _windowEventDebounceTimer.Stop();
        _windowEvents.WindowsChanged -= WindowEvents_WindowsChanged;
        _windowEvents.Dispose();
        _previewCloseTimer.Stop();
        _autoHideTimer.Stop();
        if (_dockReveal is not null)
        {
            _dockReveal.RevealRequested -= DockReveal_RevealRequested;
            _dockReveal.Close();
            _dockReveal = null;
        }
        _windowPreview?.Close();
        _windowPreview = null;
        ShellSettingsService.SettingsChanged -= SettingsChanged;
        if (_launcher is not null)
        {
            _launcher.PinRequested -= PinAppToDock;
            _launcher.Close();
            _launcher = null;
        }

        foreach (var hotKey in _hotKeys)
            hotKey.Dispose();
        _trayIcon?.Dispose();
        _trayIcon = null;
        _topBar.Close();
    }

    private void SettingsChanged(object? sender, EventArgs e)
    {
        var savedPins = ShellSettingsService.Current.PinnedApps;
        var pinsChanged = _pinnedApps.Count != savedPins.Count ||
            !_pinnedApps.Select(app => app.Target).SequenceEqual(
                savedPins.Select(app => app.Target), StringComparer.OrdinalIgnoreCase);
        if (pinsChanged)
            RefreshPinnedApps();

        var settings = ShellSettingsService.Current;
        if (settings.ShowTrayIcon != _lastShowTrayIcon)
        {
            _lastShowTrayIcon = settings.ShowTrayIcon;
            UpdateTrayIcon();
        }
        if (settings.ShowRunningApps != _lastShowRunningApps)
        {
            _lastShowRunningApps = settings.ShowRunningApps;
            UpdateWindowPolling();
        }
        if (settings.AutoHideDock != _lastAutoHideDock)
        {
            _lastAutoHideDock = settings.AutoHideDock;
            UpdateAutoHideDock();
        }

        ApplyDockAppearance();
        ResizeDock();
    }


    private void UpdateTrayIcon()
    {
        if (ShellSettingsService.Current.ShowTrayIcon)
        {
            _trayIcon ??= new TrayIconService(ShowShellFromTray, HideShellToTray, ExitFromTray);
        }
        else
        {
            _trayIcon?.Dispose();
            _trayIcon = null;
        }
    }

    private void ShowShellFromTray()
    {
        if (!IsVisible) Show();
        if (!_topBar.IsVisible) _topBar.Show();
        Activate();
    }

    private void HideShellToTray()
    {
        Hide();
        _topBar.Hide();
        _dockReveal?.Hide();
    }

    private void ExitFromTray() => Application.Current.Shutdown();

    private void ApplyDockAppearance()
    {
        var settings = ShellSettingsService.Current;
        var scale = Math.Clamp(settings.DockScale, 0.8, 1.3);
        DockSurface.RenderTransformOrigin = new Point(0.5, 0.5);
        DockSurface.RenderTransform = new ScaleTransform(scale, scale);
        DockSurface.Opacity = settings.DockOpacity;
        DockSurface.CornerRadius = new CornerRadius(settings.DockCornerRadius);
        DockSurface.BorderBrush = new SolidColorBrush(ParseAccent(settings.AccentColor));
        ApplyTaggedSize(DockSurface, "DockIcon", settings.DockIconSize);
        ApplyTaggedSize(DockSurface, "DockIconImage", settings.DockIconSize);
        ApplyTaggedMargin(DockSurface, settings.DockItemSpacing);
        VisualScaleService.ApplyTextScale(DockSurface, settings.FontScale);
        ApplyTaggedVisibility(DockSurface, "DockLabel", settings.ShowDockLabels);
        ApplyTaggedVisibility(DockSurface, "RunningLabel", settings.ShowRunningLabels);
    }


    private static Color ParseAccent(string value)
    {
        try { return (Color)ColorConverter.ConvertFromString(value); }
        catch { return Color.FromRgb(156, 203, 255); }
    }

    private static void ApplyTaggedSize(DependencyObject parent, string tag, double size)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is FrameworkElement element && string.Equals(element.Tag as string, tag, StringComparison.Ordinal))
            { element.Width = size; element.Height = size; }
            ApplyTaggedSize(child, tag, size);
        }
    }

    private static void ApplyTaggedMargin(DependencyObject parent, double spacing)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is Button button && button.Tag is PinnedAppInfo) button.Margin = new Thickness(spacing, 3, spacing, 3);
            ApplyTaggedMargin(child, spacing);
        }
    }

    private void DockItem_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!ShellSettingsService.Current.ShowDockMagnification || sender is not FrameworkElement element) return;
        var scale = ShellSettingsService.Current.DockMagnificationScale;
        element.RenderTransformOrigin = new Point(0.5, 0.5);
        element.RenderTransform = new ScaleTransform(scale, scale);
    }

    private void DockItem_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (sender is FrameworkElement element) element.RenderTransform = Transform.Identity;
    }

    private static void ApplyTaggedVisibility(DependencyObject parent, string tag, bool visible)
    {
        for (var i = 0; i < VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = VisualTreeHelper.GetChild(parent, i);
            if (child is FrameworkElement element && string.Equals(element.Tag as string, tag, StringComparison.Ordinal))
                element.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            ApplyTaggedVisibility(child, tag, visible);
        }
    }

    private void UpdateWindowPolling()
    {
        if (!IsLoaded)
            return;

        if (ShellSettingsService.Current.ShowRunningApps)
        {
            var notificationsAvailable = _windowEvents.Start();
            ShellDiagnostics.Write($"MainWindow: native window event hooks {(notificationsAvailable ? "registered" : "unavailable")}");
            _windowTimer.Interval = notificationsAvailable
                ? TimeSpan.FromSeconds(30)
                : TimeSpan.FromSeconds(6);

            RefreshRunningWindows();
            _windowTimer.Start();
        }
        else
        {
            _windowEvents.Stop();
            _windowEventDebounceTimer.Stop();
            _windowTimer.Stop();
            RefreshRunningWindows();
        }
    }

    private void WindowEvents_WindowsChanged(object? sender, EventArgs e)
    {
        if (!IsLoaded || !ShellSettingsService.Current.ShowRunningApps)
            return;

        // Coalesce bursts (for example, an application creating several windows).
        _windowEventDebounceTimer.Stop();
        _windowEventDebounceTimer.Start();
    }

    private void UpdateAutoHideDock()
    {
        if (!IsLoaded)
            return;

        if (!ShellSettingsService.Current.AutoHideDock)
        {
            _autoHideTimer.Stop();
            if (_dockReveal is not null)
            {
                _dockReveal.RevealRequested -= DockReveal_RevealRequested;
                _dockReveal.Close();
                _dockReveal = null;
            }

            if (!IsVisible)
                Show();
            return;
        }

        if (_dockReveal is null)
        {
            _dockReveal = new DockRevealWindow();
            _dockReveal.RevealRequested += DockReveal_RevealRequested;
        }

        _dockReveal.PositionStrip();
        if (IsMouseOver)
        {
            _autoHideTimer.Stop();
            _dockReveal.Hide();
            if (!IsVisible)
            {
                Show();
                WindowAnimationService.PopIn(this, 0.98, 150);
            }
        }
        else
        {
            _autoHideTimer.Stop();
            if (IsVisible)
                Hide();
            if (!_dockReveal.IsVisible)
                _dockReveal.Show();
        }
    }

    private void DockReveal_RevealRequested(object? sender, EventArgs e)
    {
        _autoHideTimer.Stop();
        _dockReveal?.Hide();
        if (!IsVisible)
        {
            Show();
            WindowAnimationService.PopIn(this, 0.98, 150);
        }
    }

    private void Dock_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!ShellSettingsService.Current.AutoHideDock)
            return;

        _autoHideTimer.Stop();
        _dockReveal?.Hide();
    }

    private void Dock_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!ShellSettingsService.Current.AutoHideDock || _openDockContextMenus > 0)
            return;

        _autoHideTimer.Stop();
        _autoHideTimer.Start();
    }

    private void DockContextMenu_Opened(object sender, RoutedEventArgs e)
    {
        _openDockContextMenus++;
        _autoHideTimer.Stop();
    }

    private void DockContextMenu_Closed(object sender, RoutedEventArgs e)
    {
        _openDockContextMenus = Math.Max(0, _openDockContextMenus - 1);
        if (ShellSettingsService.Current.AutoHideDock && !IsMouseOver && _openDockContextMenus == 0)
        {
            _autoHideTimer.Stop();
            _autoHideTimer.Start();
        }
    }

    private void AutoHideTimer_Tick(object? sender, EventArgs e)
    {
        _autoHideTimer.Stop();

        if (!ShellSettingsService.Current.AutoHideDock ||
            !IsVisible ||
            IsMouseOver ||
            _openDockContextMenus > 0)
            return;

        if (System.Windows.Input.Mouse.LeftButton == System.Windows.Input.MouseButtonState.Pressed)
        {
            // Keep the dock available while an OLE drag is still in progress.
            _autoHideTimer.Start();
            return;
        }

        Hide();
        _dockReveal?.Show();
    }

    private void RefreshPinnedApps()
    {
        _pinnedApps.Clear();
        foreach (var app in ShellSettingsService.Current.PinnedApps.Take(MaxPinnedApps))
            _pinnedApps.Add(app);

        ResizeDock();
        _ = LoadPinnedIconsAsync(_pinnedApps.ToArray());
    }

    private async Task LoadPinnedIconsAsync(IReadOnlyList<PinnedAppInfo> apps)
    {
        foreach (var app in apps)
        {
            if (app.Icon is not null || string.IsNullOrWhiteSpace(app.IconPath))
                continue;

            var icon = await Task.Run(() => ShellIconService.GetIcon(app.IconPath));
            if (icon is not null)
                app.Icon = icon;
        }

        if (IsLoaded)
            PinnedApps.Items.Refresh();
    }

    private void PinAppToDock(LaunchableApp app)
    {
        var current = ShellSettingsService.Current;
        if (current.PinnedApps.Any(pin =>
                string.Equals(pin.Target, app.ShortcutPath, StringComparison.OrdinalIgnoreCase) &&
                string.Equals(pin.Arguments, app.LaunchArguments, StringComparison.OrdinalIgnoreCase)))
            return;

        if (current.PinnedApps.Count >= MaxPinnedApps)
        {
            MessageBox.Show(this, $"The dock currently supports up to {MaxPinnedApps} pinned apps.",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var pins = current.PinnedApps.Select(CopyPinnedApp).ToList();
        pins.Add(new PinnedAppInfo
        {
            Name = app.Name,
            Target = app.ShortcutPath,
            Arguments = app.LaunchArguments,
            IconPath = string.IsNullOrWhiteSpace(app.IconPath) ? app.ShortcutPath : app.IconPath
        });

        SavePinnedApps(pins);
    }

    private void UnpinPinnedApp(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: PinnedAppInfo app })
            return;

        var pins = ShellSettingsService.Current.PinnedApps
            .Where(pin => !string.Equals(pin.Target, app.Target, StringComparison.OrdinalIgnoreCase))
            .Select(CopyPinnedApp)
            .ToList();

        SavePinnedApps(pins);
    }

    private void MovePinnedAppLeft(object sender, RoutedEventArgs e) => MovePinnedApp(sender, -1);

    private void MovePinnedAppRight(object sender, RoutedEventArgs e) => MovePinnedApp(sender, 1);

    private void MovePinnedApp(object sender, int offset)
    {
        if (sender is not MenuItem { Tag: PinnedAppInfo app })
            return;

        var pins = ShellSettingsService.Current.PinnedApps.Select(CopyPinnedApp).ToList();
        var sourceIndex = pins.FindIndex(pin =>
            string.Equals(pin.Target, app.Target, StringComparison.OrdinalIgnoreCase));

        if (ListOrderService.Move(pins, sourceIndex, offset))
            SavePinnedApps(pins);
    }

    private static PinnedAppInfo CopyPinnedApp(PinnedAppInfo app) => new()
    {
        Name = app.Name,
        Target = app.Target,
        Arguments = app.Arguments,
        IconPath = app.IconPath,
        Glyph = app.Glyph
    };

    private static void SavePinnedApps(List<PinnedAppInfo> pins)
    {
        var current = ShellSettingsService.Current;
        ShellSettingsService.Save(new ShellSettings
        {
            AnimationsEnabled = current.AnimationsEnabled,
            ShowRunningApps = current.ShowRunningApps,
            ShowSystemStatus = current.ShowSystemStatus,
            ShowMediaIsland = current.ShowMediaIsland,
            ShowClock = current.ShowClock,
            ShowDate = current.ShowDate,
            ShowCpu = current.ShowCpu,
            ShowMemory = current.ShowMemory,
            ShowBattery = current.ShowBattery,
            ShowDockLabels = current.ShowDockLabels,
            ShowRunningLabels = current.ShowRunningLabels,
            ShowBranding = current.ShowBranding,
            ShowSearch = current.ShowSearch,
            ShowNotificationsButton = current.ShowNotificationsButton,
            ShowControlCenterButton = current.ShowControlCenterButton,
            ShowTrayIcon = current.ShowTrayIcon,
            LaunchAtStartup = current.LaunchAtStartup,
            ShowDockMagnification = current.ShowDockMagnification,
            DockIconSize = current.DockIconSize,
            DockCornerRadius = current.DockCornerRadius,
            DockMagnificationScale = current.DockMagnificationScale,
            DockItemSpacing = current.DockItemSpacing,
            AccentColor = current.AccentColor,
            DockAlignment = current.DockAlignment,
            AutoHideDock = current.AutoHideDock,
            DockScale = current.DockScale,
            TopBarScale = current.TopBarScale,
            FontScale = current.FontScale,
            DockOpacity = current.DockOpacity,
            TopBarOpacity = current.TopBarOpacity,
            PinnedApps = pins
        });
    }

    private void ResizeDock()
    {
        var workArea = SystemParameters.WorkArea;
        var runningWidth = ShellSettingsService.Current.ShowRunningApps
            ? _runningWindows.Count * 60 + (_runningWindows.Count > 0 ? 24 : 0)
            : 0;
        var desiredWidth = 150 + _pinnedApps.Count * 78 + runningWidth;
        Width = Math.Min(Math.Max(600, desiredWidth), Math.Max(600, workArea.Width - 32));
        Left = DockPlacementService.CalculateLeft(
            workArea.Left, workArea.Width, Width, ShellSettingsService.Current.DockAlignment);
        Top = workArea.Bottom - Height - 12;
        _dockReveal?.PositionStrip();
    }

    private void RefreshRunningWindows()
    {
        if (!ShellSettingsService.Current.ShowRunningApps)
        {
            _runningWindows.Clear();
            RunningDivider.Visibility = Visibility.Collapsed;
            RunningApps.Visibility = Visibility.Collapsed;
            ResizeDock();
            return;
        }

        try
        {
            var snapshot = _windowCatalog.GetVisibleWindows().Take(5).ToArray();
            var handles = snapshot.Select(window => window.Handle).ToHashSet();

            for (var index = _runningWindows.Count - 1; index >= 0; index--)
            {
                if (!handles.Contains(_runningWindows[index].Handle))
                    _runningWindows.RemoveAt(index);
            }

            foreach (var window in snapshot)
            {
                var index = -1;
                for (var i = 0; i < _runningWindows.Count; i++)
                {
                    if (_runningWindows[i].Handle == window.Handle)
                    {
                        index = i;
                        break;
                    }
                }

                if (index < 0)
                {
                    _runningWindows.Add(window);
                }
                else
                {
                    var existing = _runningWindows[index];
                    if (string.Equals(existing.ExecutablePath, window.ExecutablePath,
                            StringComparison.OrdinalIgnoreCase))
                        window.Icon = existing.Icon;

                    if (existing != window)
                        _runningWindows[index] = window;
                }
            }

            // Extract icons only for new or changed running-window items. Reusing
            // the displayed model prevents repeating shell icon extraction every poll.
            _ = LoadRunningIconsAsync(_runningWindows.ToArray());

            var visibility = _runningWindows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            RunningDivider.Visibility = visibility;
            RunningApps.Visibility = visibility;
            ResizeDock();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Running window refresh failed: {ex.Message}");
        }
    }

    private async Task LoadRunningIconsAsync(IReadOnlyList<DesktopWindow> windows)
    {
        foreach (var window in windows)
        {
            if (window.Icon is not null || string.IsNullOrWhiteSpace(window.ExecutablePath))
                continue;

            var icon = await Task.Run(() => ShellIconService.GetIcon(window.ExecutablePath));
            if (icon is not null)
                window.Icon = icon;
        }

        if (IsLoaded)
            RunningApps.Items.Refresh();
    }

    private void ActivateRunningWindow(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: IntPtr handle })
        {
            CloseWindowPreview();
            WindowCatalogService.Activate(handle);
        }
    }

    private void ActivateRunningWindowFromMenu(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: IntPtr handle })
        {
            CloseWindowPreview();
            WindowCatalogService.Activate(handle);
        }
    }

    private void MinimizeRunningWindow(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: IntPtr handle })
        {
            CloseWindowPreview();
            _ = WindowCatalogService.Minimize(handle);
        }
    }

    private void CloseRunningWindow(object sender, RoutedEventArgs e)
    {
        if (sender is not MenuItem { Tag: IntPtr handle })
            return;

        CloseWindowPreview();
        if (!WindowCatalogService.RequestClose(handle))
        {
            MessageBox.Show(this,
                "That window is no longer available. The running-app list will refresh automatically.",
                "Custom Shell", MessageBoxButton.OK, MessageBoxImage.Information);
        }
    }

    private void RunningWindow_MouseEnter(object sender, System.Windows.Input.MouseEventArgs e)
    {
        DockItem_MouseEnter(sender, e);
        if (sender is not FrameworkElement { Tag: IntPtr handle } button || handle == IntPtr.Zero)
            return;

        var window = _runningWindows.FirstOrDefault(item => item.Handle == handle);
        if (window is null)
            return;

        _previewCloseTimer.Stop();

        // PointToScreen returns physical pixels. Convert it back to the WPF
        // desktop coordinate space before positioning the popup window.
        var screenPoint = button.PointToScreen(new Point(button.ActualWidth / 2, 0));
        var source = PresentationSource.FromVisual(button);
        var buttonCenter = source?.CompositionTarget is { } target
            ? target.TransformFromDevice.Transform(screenPoint)
            : screenPoint;

        var preview = GetWindowPreview();
        preview.Present(handle, window.Title, buttonCenter);
    }

    private void RunningWindow_MouseLeave(object sender, System.Windows.Input.MouseEventArgs e)
    {
        DockItem_MouseLeave(sender, e);
        ScheduleWindowPreviewClose();
    }

    private WindowPreviewWindow GetWindowPreview()
    {
        if (_windowPreview is not null)
            return _windowPreview;

        _windowPreview = new WindowPreviewWindow();
        _windowPreview.PointerEntered += (_, _) =>
        {
            _previewCloseTimer.Stop();
            _autoHideTimer.Stop();
        };
        _windowPreview.PointerLeft += (_, _) =>
        {
            ScheduleWindowPreviewClose();
            if (ShellSettingsService.Current.AutoHideDock && !IsMouseOver)
            {
                _autoHideTimer.Stop();
                _autoHideTimer.Start();
            }
        };
        return _windowPreview;
    }

    private void ScheduleWindowPreviewClose()
    {
        _previewCloseTimer.Stop();
        _previewCloseTimer.Start();
    }

    private void CloseWindowPreview()
    {
        _previewCloseTimer.Stop();
        _windowPreview?.HidePreview();
    }

    private void PinnedApp_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (sender is not Button { Tag: PinnedAppInfo app } button)
            return;

        _ignoreNextPinnedClick = false;
        _draggedPinnedApp = app;
        _pinnedDragStart = e.GetPosition(button);
    }

    private void PinnedApp_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (e.LeftButton != System.Windows.Input.MouseButtonState.Pressed ||
            _draggedPinnedApp is null ||
            sender is not Button button)
            return;

        var current = e.GetPosition(button);
        var movedEnough =
            Math.Abs(current.X - _pinnedDragStart.X) >= SystemParameters.MinimumHorizontalDragDistance ||
            Math.Abs(current.Y - _pinnedDragStart.Y) >= SystemParameters.MinimumVerticalDragDistance;

        if (!movedEnough)
            return;

        var app = _draggedPinnedApp;
        _draggedPinnedApp = null;
        _ignoreNextPinnedClick = true;
        _ = DragDrop.DoDragDrop(button, app.Target, DragDropEffects.Move);
    }

    private void PinnedApp_DragOver(object sender, DragEventArgs e)
    {
        e.Effects = e.Data.GetDataPresent(DataFormats.StringFormat)
            ? DragDropEffects.Move
            : DragDropEffects.None;
        e.Handled = true;
    }

    private void PinnedApp_Drop(object sender, DragEventArgs e)
    {
        if (sender is not Button { Tag: PinnedAppInfo target } targetButton ||
            e.Data.GetData(DataFormats.StringFormat) is not string draggedTarget)
            return;

        var pins = ShellSettingsService.Current.PinnedApps.Select(CopyPinnedApp).ToList();
        var sourceIndex = pins.FindIndex(pin =>
            string.Equals(pin.Target, draggedTarget, StringComparison.OrdinalIgnoreCase));
        var targetIndex = pins.FindIndex(pin =>
            string.Equals(pin.Target, target.Target, StringComparison.OrdinalIgnoreCase));

        if (sourceIndex < 0 || targetIndex < 0 || sourceIndex == targetIndex)
            return;

        var dropAfterTarget = e.GetPosition(targetButton).X >= targetButton.ActualWidth / 2;
        if (ListOrderService.MoveToDrop(pins, sourceIndex, targetIndex, dropAfterTarget))
            SavePinnedApps(pins);
    }

    private void LaunchPinnedApp(object sender, RoutedEventArgs e)
    {
        if (_ignoreNextPinnedClick)
        {
            _ignoreNextPinnedClick = false;
            return;
        }

        if (sender is not FrameworkElement { Tag: PinnedAppInfo app })
            return;

        Launch(app.Target, app.Arguments);
    }

    private void RegisterHotKey(IntPtr handle, int id, uint key, Action callback, string name)
    {
        try
        {
            var service = new GlobalHotKeyService(handle, id,
                GlobalHotKeyService.ModControl | GlobalHotKeyService.ModAlt, key, callback);
            _hotKeys.Add(service);
            if (!service.IsRegistered)
                Debug.WriteLine($"Global shortcut for {name} is already in use.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Global shortcut for {name} unavailable: {ex.Message}");
        }
    }

    private LauncherWindow GetLauncher()
    {
        if (_launcher is not null)
            return _launcher;

        _launcher = new LauncherWindow(_catalog);
        _launcher.PinRequested += PinAppToDock;
        return _launcher;
    }

    private void OpenLauncher(object sender, RoutedEventArgs e) => OpenLauncherWindow();
    private void OpenLauncherWindow() => GetLauncher().Present();

    private static void Launch(string fileName, string? arguments = null)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                $"Couldn't open {fileName}.\n\n{ex.Message}",
                "Custom Shell",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private void OpenExplorer(object sender, RoutedEventArgs e) => Launch("explorer.exe");
    private void OpenBrowser(object sender, RoutedEventArgs e) => Launch("https://www.google.com");
    private void OpenSettings(object sender, RoutedEventArgs e) => Launch("ms-settings:");
    private void OpenTerminal(object sender, RoutedEventArgs e) => Launch("wt.exe");
    private void OpenRecycleBin(object sender, RoutedEventArgs e) => Launch("explorer.exe", "shell:RecycleBinFolder");
}
