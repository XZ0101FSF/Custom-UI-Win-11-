namespace CustomShell.Models;

public sealed record DesktopWindow(IntPtr Handle, string Title, string ProcessName)
{
    public string Initial => string.IsNullOrWhiteSpace(ProcessName)
        ? "?"
        : ProcessName.Trim()[0].ToString().ToUpperInvariant();
}
