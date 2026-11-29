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

    [Fact]
    public void DropBeforeTargetMovesItemToTargetPosition()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.MoveToDrop(items, 0, 2, afterTarget: false);

        Assert.True(moved);
        Assert.Equal(new[] { "B", "A", "C", "D" }, items);
    }

    [Fact]
    public void DropAfterTargetMovesItemAfterTarget()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.MoveToDrop(items, 0, 2, afterTarget: true);

        Assert.True(moved);
        Assert.Equal(new[] { "B", "C", "A", "D" }, items);
    }

    [Fact]
    public void DropEarlierItemBeforeLaterTargetAccountsForRemoval()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.MoveToDrop(items, 1, 3, afterTarget: false);

        Assert.True(moved);
        Assert.Equal(new[] { "A", "C", "B", "D" }, items);
    }

    [Fact]
    public void DropLaterItemAfterEarlierTargetAccountsForRemoval()
    {
        var items = new List<string> { "A", "B", "C", "D" };

        var moved = ListOrderService.MoveToDrop(items, 3, 1, afterTarget: true);

        Assert.True(moved);
        Assert.Equal(new[] { "A", "B", "D", "C" }, items);
    }

    [Fact]
    public void DroppingOnSameItemIsNoOp()
    {
        var items = new List<string> { "A", "B", "C" };

        var moved = ListOrderService.MoveToDrop(items, 1, 1, afterTarget: true);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B", "C" }, items);
    }

    [Theory]
    [InlineData(-1, 1)]
    [InlineData(1, 3)]
    [InlineData(3, 1)]
    public void DropWithInvalidIndexIsNoOp(int sourceIndex, int targetIndex)
    {
        var items = new List<string> { "A", "B", "C" };

        var moved = ListOrderService.MoveToDrop(items, sourceIndex, targetIndex, afterTarget: false);

        Assert.False(moved);
        Assert.Equal(new[] { "A", "B", "C" }, items);
    }
}
