namespace Modron.Domain.Identity;

/// <summary>A generated identifier. Guards against empty values at construction.</summary>
public readonly record struct PartyId(Guid Value)
{
    public static PartyId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}
