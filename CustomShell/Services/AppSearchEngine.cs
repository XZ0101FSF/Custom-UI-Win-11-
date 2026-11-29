using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Deterministic ranking for the launcher's in-memory application catalog.</summary>
public static class AppSearchEngine
{
    public static IReadOnlyList<LaunchableApp> Search(
        IEnumerable<LaunchableApp> source,
        string? query,
        int limit = 40)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (limit <= 0)
            return Array.Empty<LaunchableApp>();

        if (string.IsNullOrWhiteSpace(query))
            return source.OrderBy(app => app.Name, StringComparer.OrdinalIgnoreCase)
                .Take(limit).ToArray();

        var term = query.Trim();
        return source
            .Select(app => new
            {
                App = app,
                Score = app.Name.Equals(term, StringComparison.OrdinalIgnoreCase) ? 0 :
                    app.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase) ? 1 :
                    app.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ? 2 :
                    app.Group.Contains(term, StringComparison.OrdinalIgnoreCase) ? 3 : 99
            })
            .Where(item => item.Score < 99)
            .OrderBy(item => item.Score)
            .ThenBy(item => item.App.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .Select(item => item.App)
            .ToArray();
    }
}
