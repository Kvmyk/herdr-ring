using System.Collections.Concurrent;

namespace HerdrRing.Core;

/// <summary>
/// Remembers what each slot of a list showed. The list can change between drawing and clicking,
/// and a click must open what the user saw.
/// </summary>
public sealed class SlotMemory<T>
    where T : class
{
    private readonly ConcurrentDictionary<int, T?> _drawn = new();

    public void Drawn(int slot, T? item) => _drawn[slot] = item;

    public T? Clicked(int slot) => _drawn.GetValueOrDefault(slot);
}
