namespace CustomShell.Services;

public readonly record struct WindowTileBounds(int X, int Y, int Width, int Height);

/// <summary>Partitions a monitor work area exactly, with no tile overflow or gaps.</summary>
public static class WindowTileCalculator
{
    public static IReadOnlyList<WindowTileBounds> Calculate(
        int left,
        int top,
        int width,
        int height,
        int windowCount,
        int requestedColumns)
    {
        if (windowCount < 0)
            throw new ArgumentOutOfRangeException(nameof(windowCount));
        if (windowCount == 0)
            return Array.Empty<WindowTileBounds>();
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        var columns = Math.Clamp(requestedColumns, 1, Math.Min(4, windowCount));
        var rows = (windowCount - 1) / columns + 1;
        if (width < columns || height < rows)
            throw new ArgumentOutOfRangeException(nameof(width), "The work area is too small for positive-sized tiles.");

        var tiles = new WindowTileBounds[windowCount];
        for (var index = 0; index < windowCount; index++)
        {
            var column = index % columns;
            var row = index / columns;

            var x0 = (long)width * column / columns;
            var x1 = (long)width * (column + 1) / columns;
            var y0 = (long)height * row / rows;
            var y1 = (long)height * (row + 1) / rows;

            tiles[index] = new WindowTileBounds(
                checked((int)(left + x0)),
                checked((int)(top + y0)),
                checked((int)(x1 - x0)),
                checked((int)(y1 - y0)));
        }

        return tiles;
    }
}
