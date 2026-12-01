namespace CustomShell.Services;

/// <summary>Bounded in-memory percentage history buffer for visible system metric charts.</summary>
public sealed class MetricHistoryBuffer
{
    private readonly Queue<double> _samples = new();

    public MetricHistoryBuffer(int capacity = 300)
    {
        if (capacity < 2)
            throw new ArgumentOutOfRangeException(nameof(capacity), "History capacity must be at least two samples.");

        Capacity = capacity;
    }

    public int Capacity { get; }
    public int Count => _samples.Count;

    public void Add(double? percentage)
    {
        if (percentage is not double value || !double.IsFinite(value))
            return;

        _samples.Enqueue(Math.Clamp(value, 0, 100));
        while (_samples.Count > Capacity)
            _samples.Dequeue();
    }

    /// <summary>Maps samples to a left-to-right polyline in the supplied chart rectangle.</summary>
    public IReadOnlyList<(double X, double Y)> CreatePoints(double width = 100, double height = 24)
    {
        if (!double.IsFinite(width) || width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (!double.IsFinite(height) || height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        if (_samples.Count == 0)
            return Array.Empty<(double X, double Y)>();

        var samples = _samples.ToArray();
        if (samples.Length == 1)
        {
            var y = height - samples[0] / 100d * height;
            return new[] { (0d, y), (width, y) };
        }

        return samples
            .Select((value, index) =>
                (X: index * width / (samples.Length - 1), Y: height - value / 100d * height))
            .ToArray();
    }
}
