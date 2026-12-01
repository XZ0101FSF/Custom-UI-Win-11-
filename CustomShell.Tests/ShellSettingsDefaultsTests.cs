using CustomShell.Models;
using Xunit;

namespace CustomShell.Tests;

public sealed class ShellSettingsDefaultsTests
{
    [Fact]
    public void DockAutoHideIsDisabledByDefault()
    {
        var settings = new ShellSettings();

        Assert.False(settings.AutoHideDock);
    }

    [Fact]
    public void TopBarAutoHideIsDisabledByDefault()
    {
        var settings = new ShellSettings();

        Assert.False(settings.AutoHideTopBar);
    }

    [Fact]
    public void DockAndTopBarAutoHideAreIndependent()
    {
        var settings = new ShellSettings { AutoHideDock = true };

        Assert.True(settings.AutoHideDock);
        Assert.False(settings.AutoHideTopBar);

        settings.AutoHideTopBar = true;

        Assert.True(settings.AutoHideDock);
        Assert.True(settings.AutoHideTopBar);
    }

    [Fact]
    public void StartupAndTrayRemainOptIn()
    {
        var settings = new ShellSettings();

        Assert.False(settings.LaunchAtStartup);
        Assert.False(settings.ShowTrayIcon);
    }
}
