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
}
