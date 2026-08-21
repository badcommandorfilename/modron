using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Progression;

namespace Modron.Domain.Characters;

/// <summary>The outcome of awarding experience to a character.</summary>
public sealed record CharacterAwardResult(
    Character Character,
    ImmutableArray<int> SkillLevelsGained,
    ImmutableArray<int> CharacterLevelsGained);
