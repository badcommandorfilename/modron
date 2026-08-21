namespace Modron.Domain.Quests;

/// <summary>Consecutive completed periods of one quest. See docs/GAME_DESIGN.md section 6.4.</summary>
public sealed record QuestStreak(int Length, QuestPeriod? LastCompletedPeriod)
{
    public const int MaximumTokenBonus = 5;
    public const int PeriodsForOneBonus = 5;

    public static QuestStreak None { get; } = new(0, null);

    public int TokenBonus => Math.Min(Length / PeriodsForOneBonus, MaximumTokenBonus);

    public bool IsCompletedFor(QuestPeriod period) => LastCompletedPeriod == period;

    public QuestStreak Advance(QuestCadence cadence, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(cadence);

        var period = cadence.PeriodFor(day);

        if (IsCompletedFor(period))
        {
            throw new InvalidOperationException($"The period '{period}' is already complete.");
        }

        var continues = LastCompletedPeriod == cadence.PreviousPeriod(day);

        return new QuestStreak(continues ? Length + 1 : 1, period);
    }

    /// <summary>Applies the miss rule without writing anything. A gap resets the length.</summary>
    public QuestStreak AsObservedOn(QuestCadence cadence, DateOnly day)
    {
        ArgumentNullException.ThrowIfNull(cadence);

        if (LastCompletedPeriod is null)
        {
            return None;
        }

        var current = cadence.PeriodFor(day);

        if (LastCompletedPeriod == current || LastCompletedPeriod == cadence.PreviousPeriod(day))
        {
            return this;
        }

        return this with { Length = 0 };
    }
}
