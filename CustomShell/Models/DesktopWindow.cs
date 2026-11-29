using System.Windows.Media.Imaging;

namespace CustomShell.Models;

public sealed record DesktopWindow(
    IntPtr Handle,
    string Title,
    string ProcessName,
    string ExecutablePath = "")
{
    public string Initial => string.IsNullOrWhiteSpace(ProcessName)
        ? "?"
        : ProcessName.Trim()[0].ToString().ToUpperInvariant();

    public BitmapSource? Icon { get; set; }
}
