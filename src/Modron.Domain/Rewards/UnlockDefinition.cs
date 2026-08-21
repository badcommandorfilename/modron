using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;

namespace Modron.Domain.Rewards;

public readonly record struct UnlockId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>What kind of reward an unlock is. See docs/GAME_DESIGN.md section 8.4.</summary>
public enum UnlockKind
{
    Recipe,
    Cosmetic,
    Consumable,
    Component,
    Enhancement
}

public static class UnlockKindRules
{
    /// <summary>Only a consumable may be bought more than once.</summary>
    public static bool IsRepeatable(this UnlockKind kind) => kind == UnlockKind.Consumable;
}

/// <summary>A permanent reward, gated by a standing and paid for with tokens.</summary>
public sealed record UnlockDefinition
{
    public UnlockDefinition(
        UnlockId id,
        string name,
        UnlockKind kind,
        SkillLineId skillLine,
        Standing requiredStanding,
        int cost,
        string description,
        ImmutableArray<UnlockId> requires)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(requiredStanding);

        if (cost <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cost), cost, "An unlock must cost at least one token.");
        }

        Id = id;
        Name = name;
        Kind = kind;
        SkillLine = skillLine;
        RequiredStanding = requiredStanding;
        Cost = cost;
        Description = description;
        Requires = requires.IsDefault ? [] : requires;
    }

    public UnlockId Id { get; }

    public string Name { get; }

    public UnlockKind Kind { get; }

    public SkillLineId SkillLine { get; }

    public Standing RequiredStanding { get; }

    public int Cost { get; }

    public string Description { get; }

    public ImmutableArray<UnlockId> Requires { get; }
}
