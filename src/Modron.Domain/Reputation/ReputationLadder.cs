using System.Collections.Immutable;

namespace Modron.Domain.Reputation;

/// <summary>The standing ladder of a track. See docs/GAME_DESIGN.md section 8.2.</summary>
public sealed record ReputationLadder
{
    public ReputationLadder(ImmutableArray<Standing> standings)
    {
        if (standings.IsDefaultOrEmpty)
        {
            throw new ArgumentException("A ladder needs at least one standing.", nameof(standings));
        }

        Standings = [.. standings.OrderBy(standing => standing.Rank)];
    }

    public static ReputationLadder Default { get; } = new(
    [
        Standing.Neutral,
        Standing.Friendly,
        Standing.Honored,
        Standing.Revered,
        Standing.Exalted
    ]);

    public ImmutableArray<Standing> Standings { get; }

    public Standing StandingFor(int points)
    {
        if (points < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points), points, "Reputation is never negative.");
        }

        return Standings.Last(standing => points >= standing.PointsToEnter);
    }

    public bool HasReached(ReputationProgress progress, Standing required)
    {
        ArgumentNullException.ThrowIfNull(progress);
        ArgumentNullException.ThrowIfNull(required);

        return StandingFor(progress.Points).Rank >= required.Rank;
    }

    public ReputationAwardResult Award(ReputationProgress progress, int points)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (points <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(points), points, "An award must be greater than zero.");
        }

        var before = StandingFor(progress.Points);
        var updated = new ReputationProgress(progress.Points + points);
        var after = StandingFor(updated.Points);

        var gained = Standings
            .Where(standing => standing.Rank > before.Rank && standing.Rank <= after.Rank)
            .ToImmutableArray();

        return new ReputationAwardResult(updated, gained);
    }
}
