using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using System.Windows.Interop;
using CustomShell.Models;
using CustomShell.Services;

namespace CustomShell;

public partial class MainWindow : Window
{
    private readonly AppCatalogService _catalog = new();
    private readonly WindowCatalogService _windowCatalog = new();
    private readonly ObservableCollection<DesktopWindow> _runningWindows = new();
    private readonly LauncherWindow _launcher;
    private readonly TopBarWindow _topBar;
    private readonly DispatcherTimer _windowTimer = new();
    private readonly List<GlobalHotKeyService> _hotKeys = new();

    public MainWindow()
    {
        InitializeComponent();

        _launcher = new LauncherWindow(_catalog);
        _topBar = new TopBarWindow(_catalog);
        _topBar.SetLauncher(_launcher);
        RunningApps.ItemsSource = _runningWindows;

        _windowTimer.Interval = TimeSpan.FromSeconds(2);
        _windowTimer.Tick += (_, _) => RefreshRunningWindows();

        // Build the shortcut catalogue away from the UI thread; it is cached for the session.
        _ = _catalog.LoadAsync();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        WindowAnimationService.PopIn(this, 0.98, 220);
        var workArea = SystemParameters.WorkArea;
        Width = Math.Min(880, Math.Max(600, workArea.Width - 32));
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Bottom - Height - 12;

        _topBar.Show();
        RefreshRunningWindows();
        _windowTimer.Start();

        var handle = new WindowInteropHelper(this).Handle;
        RegisterHotKey(handle, 0x51A7, 0x20, OpenLauncherWindow, "launcher");
        RegisterHotKey(handle, 0x51A8, 0x4D, _topBar.ToggleMediaPanel, "media panel");
        RegisterHotKey(handle, 0x51A9, 0x43, _topBar.ToggleControlCenterPanel, "control center");
        RegisterHotKey(handle, 0x51AA, 0x57, _topBar.ToggleMissionControlPanel, "mission control");
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _windowTimer.Stop();
        foreach (var hotKey in _hotKeys)
            hotKey.Dispose();
        _topBar.Close();
        _launcher.Close();
    }

    private void RefreshRunningWindows()
    {
        if (!ShellSettingsService.Current.ShowRunningApps)
        {
            _runningWindows.Clear();
            RunningDivider.Visibility = Visibility.Collapsed;
            RunningApps.Visibility = Visibility.Collapsed;
            return;
        }

        try
        {
            var snapshot = _windowCatalog.GetVisibleWindows().Take(5).ToArray();
            var handles = snapshot.Select(window => window.Handle).ToHashSet();
            _ = LoadRunningIconsAsync(snapshot);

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
                    _runningWindows.Add(window);
                else if (_runningWindows[index] != window)
                    _runningWindows[index] = window;
            }

            var visibility = _runningWindows.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            RunningDivider.Visibility = visibility;
            RunningApps.Visibility = visibility;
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
            WindowCatalogService.Activate(handle);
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

    private void OpenLauncher(object sender, RoutedEventArgs e) => OpenLauncherWindow();
    private void OpenLauncherWindow() => _launcher.Present();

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
