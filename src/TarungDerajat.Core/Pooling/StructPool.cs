namespace TarungDerajat.Core.Pooling;

/// <summary>
/// Allocation-free fixed-capacity pool for hot-path value types (particles, popups, afterimages, projectiles).
/// Keeps memory footprint flat and GC pressure at zero during 60 FPS combat.
/// </summary>
public sealed class StructPool<T> where T : struct
{
    private readonly T[] _items;
    private int _count;

    public StructPool(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _items = new T[capacity];
    }

    public int Capacity => _items.Length;
    public int Count => _count;

    public Span<T> ActiveSpan => _items.AsSpan(0, _count);

    public void Clear() => _count = 0;

    /// <summary>
    /// Acquires a slot by reference. When full, overwrites the oldest slot (ring behavior) so combat never stalls or allocates.
    /// </summary>
    public ref T Acquire()
    {
        if (_count < _items.Length)
        {
            ref T slot = ref _items[_count++];
            slot = default;
            return ref slot;
        }

        // Overwrite slot 0 when saturated (oldest entry)
        ref T recycled = ref _items[0];
        recycled = default;
        return ref recycled;
    }

    /// <summary>
    /// Removes item at index in O(1) via swap-with-last.
    /// </summary>
    public void RemoveAtSwapBack(int index)
    {
        int last = --_count;
        if (index < last)
        {
            _items[index] = _items[last];
        }
        _items[last] = default;
    }
}
