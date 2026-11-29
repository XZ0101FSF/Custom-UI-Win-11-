using System.Collections.Concurrent;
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
            return _loadTask ??= Task.Run(() => LoadCore(cancellationToken), cancellationToken);
    }

    public IReadOnlyList<LaunchableApp> Search(string? query, int limit = 40)
    {
        var apps = Apps;
        if (string.IsNullOrWhiteSpace(query))
            return apps.Take(limit).ToArray();

        var term = query.Trim();
        return apps
            .Select(app => new
            {
                App = app,
                Score = app.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? 0 :
                    app.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ? 1 :
                    app.Group.Contains(term, StringComparison.OrdinalIgnoreCase) ? 2 : 99
            })
            .Where(item => item.Score < 99)
            .OrderBy(item => item.Score)
            .ThenBy(item => item.App.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .Select(item => item.App)
            .ToArray();
    }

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
                foreach (var shortcut in Directory.EnumerateFiles(programs, "*.lnk", SearchOption.AllDirectories))
                {
                    cancellationToken.ThrowIfCancellationRequested();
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
            catch (IOException)
            {
                // A shortcut may disappear while the catalog is being read.
            }
        }

        var result = found.Values
            .OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase)
            .ToArray();

        lock (_sync)
            _apps = result;
    }
}
