namespace CustomShell.Services;

/// <summary>Small, deterministic collection-order helper used by dock pin management.</summary>
public static class ListOrderService
{
    /// <summary>Moves an item before or after a target's original position.</summary>
    public static bool MoveToDrop<T>(IList<T> items, int sourceIndex, int targetIndex, bool afterTarget)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (sourceIndex < 0 || sourceIndex >= items.Count ||
            targetIndex < 0 || targetIndex >= items.Count ||
            sourceIndex == targetIndex)
            return false;

        var destination = targetIndex + (afterTarget ? 1 : 0);
        if (sourceIndex < destination)
            destination--;

        return Move(items, sourceIndex, destination - sourceIndex);
    }

    /// <summary>Moves an item by a relative offset, clamped to the collection boundaries.</summary>
    public static bool Move<T>(IList<T> items, int sourceIndex, int offset)
    {
        ArgumentNullException.ThrowIfNull(items);

        if (offset == 0 || sourceIndex < 0 || sourceIndex >= items.Count)
            return false;

        var destination = (int)Math.Clamp((long)sourceIndex + offset, 0L, items.Count - 1L);
        if (destination == sourceIndex)
            return false;

        var item = items[sourceIndex];
        items.RemoveAt(sourceIndex);
        items.Insert(destination, item);
        return true;
    }
}
