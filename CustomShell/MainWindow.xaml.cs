using System.Diagnostics;
using System.Windows;

namespace CustomShell;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Window_Loaded(object sender, RoutedEventArgs e)
    {
        var workArea = SystemParameters.WorkArea;
        Left = workArea.Left + (workArea.Width - Width) / 2;
        Top = workArea.Bottom - Height - 12;
    }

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

    private void OpenExplorer(object sender, RoutedEventArgs e) =>
        Launch("explorer.exe");

    private void OpenBrowser(object sender, RoutedEventArgs e) =>
        Launch("https://www.google.com");

    private void OpenSettings(object sender, RoutedEventArgs e) =>
        Launch("ms-settings:");

    private void OpenTerminal(object sender, RoutedEventArgs e) =>
        Launch("wt.exe");

    private void OpenRecycleBin(object sender, RoutedEventArgs e) =>
        Launch("explorer.exe", "shell:RecycleBinFolder");
}
