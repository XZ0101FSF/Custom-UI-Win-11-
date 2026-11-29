using System.IO;
using System.Text;

namespace CustomShell.Services;

/// <summary>Best-effort startup diagnostics used to investigate native Windows failures.</summary>
internal static class ShellDiagnostics
{
    private static readonly object Sync = new();

    public static string LogPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "CustomShell",
        "startup.log");

    public static void Write(string message, Exception? exception = null)
    {
        try
        {
            var path = LogPath;
            var directory = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(directory))
                Directory.CreateDirectory(directory);

            var line = new StringBuilder()
                .Append(DateTimeOffset.Now.ToString("O"))
                .Append("  ")
                .Append(message);

            if (exception is not null)
                line.AppendLine().Append(exception);

            lock (Sync)
                File.AppendAllText(path, line.AppendLine().ToString(), Encoding.UTF8);
        }
        catch
        {
            // Diagnostics must never prevent the shell from starting or exiting.
        }
    }
}
