namespace CustomShell.Services;

/// <summary>Small, deterministic collection-order helper used by dock pin management.</summary>
public static class ListOrderService
{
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
