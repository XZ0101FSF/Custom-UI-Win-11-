using System.Collections.Concurrent;
using System.IO;
using System.Security;
using System.Diagnostics;
using System.Text;
using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>
/// Reads Start Menu shortcuts once and keeps a small in-memory launch catalog.
/// It deliberately avoids icon extraction and periodic rescanning to keep idle cost low.
/// </summary>
public sealed class AppCatalogService
{
    private readonly object _sync = new();
    private IReadOnlyList<LaunchableApp> _apps = Array.Empty<LaunchableApp>();
    private Task? _loadTask;

    public IReadOnlyList<LaunchableApp> Apps
    {
        get
        {
            lock (_sync)
                return _apps;
        }
    }

    public Task LoadAsync(CancellationToken cancellationToken = default)
    {
        lock (_sync)
        {
            // A cancelled or failed scan must not permanently poison this catalog.
            // The next launcher open can retry with a fresh task.
            if (_loadTask is { IsCanceled: true } or { IsFaulted: true })
                _loadTask = null;

            return _loadTask ??= Task.Run(() => LoadCore(cancellationToken), cancellationToken);
        }
    }

    public IReadOnlyList<LaunchableApp> Search(string? query, int limit = 40) =>
        AppSearchEngine.Search(Apps, query, limit);

    private void LoadCore(CancellationToken cancellationToken)
    {
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            Environment.GetFolderPath(Environment.SpecialFolder.CommonStartMenu)
        }.Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase);

        var found = new ConcurrentDictionary<string, LaunchableApp>(StringComparer.OrdinalIgnoreCase);

        foreach (var root in roots)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var programs = Path.Combine(root, "Programs");
            if (!Directory.Exists(programs))
                continue;

            try
            {
                foreach (var shortcut in Directory.EnumerateFiles(programs, "*", SearchOption.AllDirectories))
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var extension = Path.GetExtension(shortcut);
                    if (!extension.Equals(".lnk", StringComparison.OrdinalIgnoreCase) &&
                        !extension.Equals(".url", StringComparison.OrdinalIgnoreCase) &&
                        !extension.Equals(".appref-ms", StringComparison.OrdinalIgnoreCase))
                        continue;

                    var name = Path.GetFileNameWithoutExtension(shortcut);
                    if (string.IsNullOrWhiteSpace(name))
                        continue;

                    var relative = Path.GetRelativePath(programs, shortcut);
                    var group = Path.GetDirectoryName(relative) is { Length: > 0 } folder
                        ? folder.Replace(Path.DirectorySeparatorChar, ' ')
                        : "Applications";

                    found.TryAdd(shortcut, new LaunchableApp(name, shortcut, group));
                }
            }
            catch (UnauthorizedAccessException)
            {
                // Some Start Menu entries are protected; skipping them is expected.
            }
            catch (SecurityException)
            {
                // Security policy can block individual Start Menu folders.
            }
            catch (IOException)
            {
                // A shortcut may disappear while the catalog is being read.
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        foreach (var packagedApp in LoadPackagedApps(cancellationToken))
            found.TryAdd($"packaged:{packagedApp.LaunchArguments}", packagedApp);

        var result = found.Values
            .OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        lock (_sync)
            _apps = result;
    }

    private static IReadOnlyList<LaunchableApp> LoadPackagedApps(CancellationToken cancellationToken)
    {
        if (!OperatingSystem.IsWindows())
            return Array.Empty<LaunchableApp>();

        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = "-NoLogo -NoProfile -NonInteractive -Command \"[Console]::OutputEncoding = New-Object System.Text.UTF8Encoding; Get-StartApps | Select-Object Name, AppID | ConvertTo-Json -Compress\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = false,
                StandardOutputEncoding = Encoding.UTF8
            }
        };

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!process.Start())
                return Array.Empty<LaunchableApp>();

            using var registration = cancellationToken.Register(() =>
            {
                try { if (!process.HasExited) process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
            });

            var outputTask = process.StandardOutput.ReadToEndAsync(cancellationToken);
            if (!process.WaitForExit(3500))
            {
                try { process.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) { }
                return Array.Empty<LaunchableApp>();
            }

            cancellationToken.ThrowIfCancellationRequested();
            if (process.ExitCode != 0)
                return Array.Empty<LaunchableApp>();

            var output = outputTask.GetAwaiter().GetResult();
            return PackagedAppCatalogReader.Parse(output);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is InvalidOperationException or
                                   System.ComponentModel.Win32Exception or
                                   IOException or
                                   System.Text.Json.JsonException)
        {
            // Packaged-app discovery is optional; classic Start Menu shortcuts remain available.
            return Array.Empty<LaunchableApp>();
        }
    }
}
