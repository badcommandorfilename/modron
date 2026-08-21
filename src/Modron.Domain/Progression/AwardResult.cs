using System.Collections.Immutable;

namespace Modron.Domain.Progression;

/// <summary>The outcome of an experience award, with every level crossed.</summary>
public sealed record AwardResult(LevelProgress Progress, ImmutableArray<int> LevelsGained)
{
    public bool LevelledUp => LevelsGained.Length > 0;
}
