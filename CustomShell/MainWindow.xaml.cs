using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using CustomShell.Services;

namespace CustomShell;

public partial class MainWindow : Window
{
    private readonly AppCatalogService _catalog = new();
    private readonly LauncherWindow _launcher;
    private readonly TopBarWindow _topBar;
    private GlobalHotKeyService? _hotKey;

    public MainWindow()
    {
        InitializeComponent();

        _launcher = new LauncherWindow(_catalog);
        _topBar = new TopBarWindow(_catalog);
        _topBar.SetLauncher(_launcher);

        // Build the shortcut catalogue away from the UI thread; it is cached for the session.
        _ = _catalog.LoadAsync();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Bottom - Height - 12;

        _topBar.Show();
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
        _hotKey?.Dispose();
        _topBar.Close();
        _launcher.Close();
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
