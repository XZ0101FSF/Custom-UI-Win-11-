using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class ListOrderServiceTests
{
    [Fact]
    public void MoveToEarlierPositionPreservesOtherItems()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.Move(items, 2, -1);

        Assert.True(moved);
        Assert.Equal(new[] { "A", "C", "B", "D" }, items);
    }

    [Fact]
    public void MoveToLaterPositionPreservesOtherItems()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.Move(items, 1, 2);

        Assert.True(moved);
        Assert.Equal(new[] { "A", "C", "D", "B" }, items);
    }

    [Fact]
    public void MoveBeyondEndClampsToLastItem()
    {
        var items = new List<string> { "A", "B", "C" };

        var moved = ListOrderService.Move(items, 0, 50);

        Assert.True(moved);
        Assert.Equal(new[] { "B", "C", "A" }, items);
    }

    [Fact]
    public void MoveBeforeStartClampsToFirstItem()
    {
        var items = new List<string> { "A", "B", "C" };

        var moved = ListOrderService.Move(items, 2, -50);

        Assert.True(moved);
        Assert.Equal(new[] { "C", "A", "B" }, items);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void InvalidSourceIndexDoesNotChangeCollection(int index)
    {
        var items = new List<string> { "A", "B", "C" };

        var moved = ListOrderService.Move(items, index, 1);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B", "C" }, items);
    }

    [Fact]
    public void ZeroOffsetDoesNotChangeCollection()
    {
        var items = new List<string> { "A", "B" };

        var moved = ListOrderService.Move(items, 0, 0);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B" }, items);
    }

    [Fact]
    public void EmptyCollectionDoesNotChange()
    {
        var items = new List<string>();

        var moved = ListOrderService.Move(items, 0, 1);

        Assert.False(moved);
        Assert.Empty(items);
    }
}
