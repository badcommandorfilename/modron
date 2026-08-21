using System.Collections.Immutable;

namespace Modron.Domain.Rewards;

/// <summary>Unlocks a character owns. A consumable is held with a count.</summary>
public sealed record OwnedUnlocks
{
    private OwnedUnlocks(ImmutableDictionary<UnlockId, int> counts)
    {
        Counts = counts;
    }

    public static OwnedUnlocks None { get; } = new(ImmutableDictionary<UnlockId, int>.Empty);

    public ImmutableDictionary<UnlockId, int> Counts { get; }

    public bool Contains(UnlockId id) => Counts.ContainsKey(id);

    public int CountOf(UnlockId id) => Counts.GetValueOrDefault(id, 0);

    public OwnedUnlocks Add(UnlockId id) =>
        new(Counts.SetItem(id, CountOf(id) + 1));

    public OwnedUnlocks Consume(UnlockId id)
    {
        var held = CountOf(id);

        if (held == 0)
        {
            throw new InvalidOperationException($"The character does not hold '{id}'.");
        }

        return held == 1
            ? new OwnedUnlocks(Counts.Remove(id))
            : new OwnedUnlocks(Counts.SetItem(id, held - 1));
    }
}
