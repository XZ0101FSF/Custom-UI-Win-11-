using System.IO;
using System.Text.Json.Serialization;
using System.Windows.Media.Imaging;

namespace CustomShell.Models;

public sealed class PinnedAppInfo
{
    public string Name { get; set; } = "App";
    public string Target { get; set; } = string.Empty;
    public string Arguments { get; set; } = string.Empty;
    public string IconPath { get; set; } = string.Empty;
    public string Glyph { get; set; } = string.Empty;

    [JsonIgnore]
    public BitmapSource? Icon { get; set; }

    [JsonIgnore]
    public string Fallback => string.IsNullOrWhiteSpace(Glyph) ? Initial : Glyph;

    [JsonIgnore]
    public string Initial => string.IsNullOrWhiteSpace(Name) ? "?" : Name.Trim()[0].ToString().ToUpperInvariant();

    public static List<PinnedAppInfo> CreateDefaults()
    {
        var windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var explorer = Path.Combine(windows, "explorer.exe");

        return
        [
            new() { Name = "Files", Target = explorer, IconPath = explorer, Glyph = "📁" },
            new() { Name = "Browser", Target = "https://www.google.com", Glyph = "🌐" },
            new() { Name = "Settings", Target = "ms-settings:", Glyph = "⚙" },
            new() { Name = "Terminal", Target = "wt.exe", Glyph = "›_" },
            new() { Name = "Trash", Target = "explorer.exe", Arguments = "shell:RecycleBinFolder", IconPath = explorer, Glyph = "♲" }
        ];
    }
}
