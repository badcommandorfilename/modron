using System.Collections.Immutable;
using Modron.Domain.Reputation;

namespace Modron.Domain.Characters;

/// <summary>The outcome of awarding reputation to a character.</summary>
public sealed record CharacterReputationResult(
    Character Character,
    ImmutableArray<Standing> StandingsGained);
