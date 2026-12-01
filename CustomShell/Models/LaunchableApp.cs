using System.Windows.Media.Imaging;

namespace CustomShell.Models;

public sealed record LaunchableApp(
    string Name,
    string ShortcutPath,
    string Group,
    string LaunchArguments = "",
    string IconPath = "")
{
    public string Initial => string.IsNullOrWhiteSpace(Name)
        ? "?"
        : Name.Trim()[0].ToString().ToUpperInvariant();

    public BitmapSource? Icon { get; set; }
}