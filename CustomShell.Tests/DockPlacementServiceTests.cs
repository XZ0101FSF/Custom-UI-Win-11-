using CustomShell.Models;
using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class DockPlacementServiceTests
{
    [Fact]
    public void LeftAlignmentUsesConfiguredMargin()
    {
        var left = DockPlacementService.CalculateLeft(0, 1440, 800, DockAlignmentOption.Left);

        Assert.Equal(16, left);
    }

    [Fact]
    public void CenterAlignmentCentersDockWithinWorkArea()
    {
        var left = DockPlacementService.CalculateLeft(0, 1440, 800, DockAlignmentOption.Center);

        Assert.Equal(320, left);
    }

    [Fact]
    public void RightAlignmentUsesConfiguredMargin()
    {
        var left = DockPlacementService.CalculateLeft(0, 1440, 800, DockAlignmentOption.Right);

        Assert.Equal(624, left);
    }

    [Fact]
    public void AlignmentRespectsNonZeroMonitorOrigin()
    {
        var left = DockPlacementService.CalculateLeft(1280, 1920, 800, DockAlignmentOption.Center);

        Assert.Equal(1840, left);
    }

    [Fact]
    public void OversizedDockIsClampedToWorkArea()
    {
        var left = DockPlacementService.CalculateLeft(0, 640, 900, DockAlignmentOption.Right);

        Assert.Equal(16, left);
    }

    [Fact]
    public void UnknownAlignmentFallsBackToCenter()
    {
        var left = DockPlacementService.CalculateLeft(0, 1440, 800, (DockAlignmentOption)999);

        Assert.Equal(320, left);
    }
}
