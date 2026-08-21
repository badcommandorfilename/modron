using System.Collections.Immutable;

namespace Modron.Domain.Reputation;

/// <summary>Points earned on one reputation track. Never falls.</summary>
public sealed record ReputationProgress(int Points)
{
    public static ReputationProgress AtStart { get; } = new(0);
}

public sealed record ReputationAwardResult(
    ReputationProgress Progress,
    ImmutableArray<Standing> StandingsGained)
{
    public bool StandingRose => StandingsGained.Length > 0;
}
