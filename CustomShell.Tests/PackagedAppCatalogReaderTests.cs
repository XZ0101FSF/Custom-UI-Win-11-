using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class PackagedAppCatalogReaderTests
{
    [Fact]
    public void ParsesArrayAndBuildsAppsFolderLaunchTarget()
    {
        const string json = """
            [
              { "Name": "Calculator", "AppID": "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App" },
              { "Name": "Photos", "AppID": "Microsoft.Windows.Photos_8wekyb3d8bbwe!App" }
            ]
            """;

        var apps = PackagedAppCatalogReader.Parse(json);

        Assert.Equal(2, apps.Count);
        Assert.Equal("Calculator", apps[0].Name);
        Assert.Equal("explorer.exe", apps[0].ShortcutPath);
        Assert.Equal("shell:AppsFolder\\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", apps[0].LaunchArguments);
        Assert.Equal("explorer.exe", apps[0].IconPath);
        Assert.Equal("Packaged apps", apps[0].Group);
    }

    [Fact]
    public void ParsesSingleObjectAndIgnoresInvalidOrDuplicateEntries()
    {
        const string json = """
            { "Name": "  Settings  ", "AppID": "settings!App" }
            """;
        var single = PackagedAppCatalogReader.Parse(json);
        Assert.Single(single);
        Assert.Equal("Settings", single[0].Name);

        const string mixed = """
            [
              { "Name": "Settings", "AppID": "settings!App" },
              { "Name": "Duplicate", "AppID": "SETTINGS!APP" },
              { "Name": "", "AppID": "empty!App" },
              { "Name": "No id" },
              null
            ]
            """;
        var results = PackagedAppCatalogReader.Parse(mixed);
        Assert.Single(results);
        Assert.Equal("Settings", results[0].Name);
    }

    [Fact]
    public void EmptyCatalogReturnsNoApps()
    {
        Assert.Empty(PackagedAppCatalogReader.Parse(""));
        Assert.Empty(PackagedAppCatalogReader.Parse("[]"));
    }
}