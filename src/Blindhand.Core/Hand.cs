using System.Collections;

namespace Blindhand.Core;

public sealed record HandSlot(Card Card, CardKnowledge Knowledge);

/// <summary>Ordered list of HandSlot; index 0 is the oldest (least recently drawn) card, the chop.</summary>
public sealed class Hand : IEnumerable<HandSlot>
{
    private readonly List<HandSlot> _slots = [];

    public int Count => _slots.Count;
    public HandSlot this[int index] => _slots[index];

    public void Add(HandSlot slot) => _slots.Add(slot);

    public void RemoveAt(int index) => _slots.RemoveAt(index);

    public IEnumerator<HandSlot> GetEnumerator() => _slots.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
