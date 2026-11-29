using CustomShell.Models;
using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class AppSearchEngineTests
{
    private static readonly LaunchableApp[] Apps =
    [
        new("Visual Studio Code", @"C:\Apps\Code.lnk", "Development"),
        new("Google Chrome", @"C:\Apps\Chrome.lnk", "Internet"),
        new("Chrome Remote Desktop", @"C:\Apps\ChromeRemote.lnk", "Internet"),
        new("Windows Terminal", @"C:\Apps\Terminal.lnk", "System")
    ];

    [Fact]
    public void ExactMatchRanksBeforePrefixAndContains()
    {
        var results = AppSearchEngine.Search(Apps, "Google Chrome");
        Assert.Equal("Google Chrome", results[0].Name);
    }

    [Fact]
    public void SearchIsCaseInsensitiveAndTrimsWhitespace()
    {
        var results = AppSearchEngine.Search(Apps, "  cHrOmE  ");
        Assert.Equal(2, results.Count);
        Assert.Equal("Chrome Remote Desktop", results[0].Name);
    }

    [Fact]
    public void GroupNameCanBeSearched()
    {
        var results = AppSearchEngine.Search(Apps, "Development");
        Assert.Single(results);
        Assert.Equal("Visual Studio Code", results[0].Name);
    }

    [Fact]
    public void EmptyQueryReturnsAlphabeticalResultsAndHonorsLimit()
    {
        var results = AppSearchEngine.Search(Apps, null, limit: 2);
        Assert.Equal(2, results.Count);
        Assert.Equal("Chrome Remote Desktop", results[0].Name);
        Assert.Equal("Google Chrome", results[1].Name);
    }

    [Fact]
    public void FuzzySearchSupportsApplicationAbbreviations()
    {
        var results = AppSearchEngine.Search(Apps, "vsc");
        Assert.Single(results);
        Assert.Equal("Visual Studio Code", results[0].Name);
    }

    [Fact]
    public void NameMatchesRankAheadOfGroupMatches()
    {
        var results = AppSearchEngine.Search(Apps, "Chrome");
        Assert.Equal("Chrome Remote Desktop", results[0].Name);
        Assert.Equal("Google Chrome", results[1].Name);
    }

    [Fact]
    public void NoMatchReturnsEmptyResults()
    {
        Assert.Empty(AppSearchEngine.Search(Apps, "definitely-not-installed"));
    }

    [Fact]
    public void NonPositiveLimitReturnsEmptyResults()
    {
        Assert.Empty(AppSearchEngine.Search(Apps, "", limit: 0));
    }
}
