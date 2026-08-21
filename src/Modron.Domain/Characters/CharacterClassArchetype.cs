using System.Collections.Immutable;
using Modron.Domain.Identity;

namespace Modron.Domain.Characters;

public readonly record struct CharacterClassId(string Value)
{
    public override string ToString() => Value;
}

/// <summary>An archetype a person chooses. Never restricts what the character may do.</summary>
public sealed record CharacterClassArchetype(
    CharacterClassId Id,
    string Name,
    string Role,
    string Duties,
    ImmutableArray<SkillLineId> FavouredSkillLines)
{
    public const int FavouredReputationBonus = 1;

    public bool Favours(SkillLineId line) => FavouredSkillLines.Contains(line);

    public int ReputationBonusFor(SkillLineId line) => Favours(line) ? FavouredReputationBonus : 0;
}
