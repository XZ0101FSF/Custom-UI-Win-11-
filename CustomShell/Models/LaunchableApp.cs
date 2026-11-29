namespace CustomShell.Models;

public sealed record LaunchableApp(string Name, string ShortcutPath, string Group)
{
    public string Initial => string.IsNullOrWhiteSpace(Name)
        ? "?"
        : Name.Trim()[0].ToString().ToUpperInvariant();
}
