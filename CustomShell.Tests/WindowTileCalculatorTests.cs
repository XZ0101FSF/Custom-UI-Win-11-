using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class WindowTileCalculatorTests
{
    [Fact]
    public void FourColumnsExactlyFillTheWorkArea()
    {
        var tiles = WindowTileCalculator.Calculate(0, 0, 1024, 768, 4, 4);

        Assert.Equal(4, tiles.Count);
        Assert.Equal(new WindowTileBounds(0, 0, 256, 768), tiles[0]);
        Assert.Equal(new WindowTileBounds(768, 0, 256, 768), tiles[3]);
        Assert.Equal(1024, tiles.Max(tile => tile.X + tile.Width));
    }

    [Fact]
    public void PartialLastRowDoesNotOverflowWorkArea()
    {
        var tiles = WindowTileCalculator.Calculate(100, 50, 1001, 701, 5, 3);

        Assert.Equal(5, tiles.Count);
        Assert.Equal(new WindowTileBounds(100, 50, 333, 350), tiles[0]);
        Assert.Equal(1101, tiles.Max(tile => tile.X + tile.Width));
        Assert.Equal(751, tiles.Max(tile => tile.Y + tile.Height));
        Assert.All(tiles, tile => Assert.True(tile.Width > 0 && tile.Height > 0));
    }

    [Fact]
    public void NonZeroOriginIsPreserved()
    {
        var tiles = WindowTileCalculator.Calculate(-1920, 30, 1920, 1050, 2, 2);

        Assert.Equal(-1920, tiles[0].X);
        Assert.Equal(-960, tiles[1].X);
        Assert.Equal(30, tiles[0].Y);
    }

    [Fact]
    public void RequestedColumnCountIsClampedToFour()
    {
        var tiles = WindowTileCalculator.Calculate(0, 0, 1000, 600, 6, 10);

        Assert.Equal(6, tiles.Count);
        Assert.Equal(250, tiles[0].Width);
        Assert.Equal(750, tiles[3].X);
        Assert.Equal(300, tiles[0].Height);
    }

    [Fact]
    public void RequestedColumnsAreClampedToAtLeastOne()
    {
        var tiles = WindowTileCalculator.Calculate(0, 0, 800, 600, 3, 0);

        Assert.Equal(3, tiles.Count);
        Assert.All(tiles, tile => Assert.Equal(800, tile.Width));
        Assert.Equal(200, tiles[0].Height);
    }

    [Fact]
    public void EmptyWindowListProducesNoTiles()
    {
        Assert.Empty(WindowTileCalculator.Calculate(0, 0, 800, 600, 0, 2));
    }

    [Fact]
    public void NonPositiveWorkAreaIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WindowTileCalculator.Calculate(0, 0, 0, 600, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WindowTileCalculator.Calculate(0, 0, 800, -1, 1, 1));
    }

    [Fact]
    public void TooSmallWorkAreaIsRejectedInsteadOfOverlappingWindows()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WindowTileCalculator.Calculate(0, 0, 2, 100, 3, 3));
    }

    [Fact]
    public void NegativeWindowCountIsRejected()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            WindowTileCalculator.Calculate(0, 0, 800, 600, -1, 2));
    }
}
