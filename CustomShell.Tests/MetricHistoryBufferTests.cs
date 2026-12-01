using CustomShell.Services;
using Xunit;

namespace CustomShell.Tests;

public sealed class MetricHistoryBufferTests
{
    [Fact]
    public void EmptyHistoryReturnsNoPoints()
    {
        var history = new MetricHistoryBuffer();

        Assert.Empty(history.CreatePoints());
    }

    [Fact]
    public void NullAndNonFiniteSamplesAreIgnored()
    {
        var history = new MetricHistoryBuffer();

        history.Add(null);
        history.Add(double.NaN);
        history.Add(double.PositiveInfinity);

        Assert.Equal(0, history.Count);
    }

    [Fact]
    public void SamplesAreClampedToPercentageRange()
    {
        var history = new MetricHistoryBuffer();
        history.Add(-25);
        history.Add(140);

        var points = history.CreatePoints();

        Assert.Equal(24, points[0].Y);
        Assert.Equal(0, points[1].Y);
    }

    [Fact]
    public void HistoryDropsOldestSampleAfterCapacityIsReached()
    {
        var history = new MetricHistoryBuffer(capacity: 3);
        history.Add(10);
        history.Add(20);
        history.Add(30);
        history.Add(40);

        var points = history.CreatePoints();

        Assert.Equal(3, history.Count);
        Assert.Equal(0, points[0].X);
        Assert.Equal(100, points[^1].X);
        Assert.Equal(19.2, points[0].Y, 5);
    }


    [Fact]
    public void DefaultHistoryRetainsFifteenMinutesAtThreeSecondSampling()
    {
        var history = new MetricHistoryBuffer();

        Assert.Equal(300, history.Capacity);
        for (var sample = 0; sample < 310; sample++)
            history.Add(sample % 101);

        Assert.Equal(300, history.Count);
        Assert.Equal(0, history.CreatePoints()[0].X);
        Assert.Equal(100, history.CreatePoints()[^1].X);
    }

    [Fact]
    public void OneSampleProducesAVisibleHorizontalLine()
    {
        var history = new MetricHistoryBuffer();
        history.Add(50);

        var points = history.CreatePoints(width: 80, height: 20);

        Assert.Equal(2, points.Count);
        Assert.Equal((0d, 10d), points[0]);
        Assert.Equal((80d, 10d), points[1]);
    }

    [Theory]
    [InlineData(0, 24)]
    [InlineData(100, 0)]
    public void PercentageMapsToExpectedVerticalCoordinate(double percentage, double expectedY)
    {
        var history = new MetricHistoryBuffer();
        history.Add(percentage);

        Assert.All(history.CreatePoints(height: 24), point => Assert.Equal(expectedY, point.Y));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void InvalidCapacityIsRejected(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new MetricHistoryBuffer(capacity));
    }
}
