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
    private GlobalHotKeyService? _hotKey;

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

        try
        {
            _hotKey = new GlobalHotKeyService(new WindowInteropHelper(this).Handle, OpenLauncherWindow);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Global launcher shortcut unavailable: {ex.Message}");
        }
    }

    private void Window_Closed(object? sender, EventArgs e)
    {
        _windowTimer.Stop();
        _hotKey?.Dispose();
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

    private void ActivateRunningWindow(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: IntPtr handle })
            WindowCatalogService.Activate(handle);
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
