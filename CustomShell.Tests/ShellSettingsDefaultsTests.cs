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
    
    [Fact]
    public void NormalizeClampsInvalidAppearanceValues()
    {
        var settings = new ShellSettings
        {
            DockIconSize = double.NaN,
            DockCornerRadius = 900,
            DockMagnificationScale = double.PositiveInfinity,
            DockScale = -10,
            TopBarOpacity = 5,
            FontScale = double.NegativeInfinity,
            AccentColor = "not-a-color"
        };

        settings.Normalize();

        Assert.Equal(36, settings.DockIconSize);
        Assert.Equal(36, settings.DockCornerRadius);
        Assert.Equal(1.18, settings.DockMagnificationScale);
        Assert.Equal(0.8, settings.DockScale);
        Assert.Equal(1, settings.TopBarOpacity);
        Assert.Equal(1, settings.FontScale);
        Assert.Equal("#9CCBFF", settings.AccentColor);
    }

    [Fact]
    public void NormalizeRepairsInvalidAlignmentAndPinnedApps()
    {
        var settings = new ShellSettings
        {
            DockAlignment = (DockAlignmentOption)999,
            PinnedApps = null!
        };

        settings.Normalize();

        Assert.Equal(DockAlignmentOption.Center, settings.DockAlignment);
        Assert.NotNull(settings.PinnedApps);
        Assert.NotEmpty(settings.PinnedApps);
    }
}
