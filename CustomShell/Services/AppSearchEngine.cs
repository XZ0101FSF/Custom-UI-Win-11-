using CustomShell.Models;

namespace CustomShell.Services;

/// <summary>Deterministic, fuzzy ranking for the launcher's cached application catalog.</summary>
public static class AppSearchEngine
{
    private const int NoMatch = int.MaxValue;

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
                Score = GetScore(app, term)
            })
            .Where(item => item.Score < NoMatch)
            .OrderBy(item => item.Score)
            .ThenBy(item => item.App.Name, StringComparer.OrdinalIgnoreCase)
            .Take(limit)
            .Select(item => item.App)
            .ToArray();
    }

    private static int GetScore(LaunchableApp app, string term)
    {
        if (app.Name.Equals(term, StringComparison.OrdinalIgnoreCase))
            return 0;

        if (app.Name.StartsWith(term, StringComparison.OrdinalIgnoreCase))
            return 10;

        var containsIndex = app.Name.IndexOf(term, StringComparison.OrdinalIgnoreCase);
        if (containsIndex >= 0)
            return 30 + containsIndex;

        var fuzzy = FuzzySubsequenceScore(app.Name, term);
        if (fuzzy < NoMatch)
            return 100 + fuzzy;

        if (app.Group.Contains(term, StringComparison.OrdinalIgnoreCase))
            return 500;

        return NoMatch;
    }

    /// <summary>
    /// Returns a lower score for tight character sequences and word-boundary matches.
    /// This supports short app abbreviations without a costly edit-distance matrix.
    /// </summary>
    private static int FuzzySubsequenceScore(string candidate, string query)
    {
        var lastIndex = -1;
        var gapPenalty = 0;
        var boundaryBonus = 0;

        foreach (var character in query)
        {
            var index = candidate.IndexOf(character.ToString(), lastIndex + 1, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
                return NoMatch;

            if (lastIndex >= 0)
                gapPenalty += index - lastIndex - 1;

            if (index == 0 || char.IsWhiteSpace(candidate[index - 1]))
                boundaryBonus += 2;

            lastIndex = index;
        }

        return Math.Max(0, gapPenalty - boundaryBonus);
    }
}
