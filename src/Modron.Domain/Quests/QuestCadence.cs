using System.Collections.Immutable;
using System.Globalization;

namespace Modron.Domain.Quests;

public enum CadenceKind
{
    Daily,
    Weekly,
    Monthly,
    Once
}

/// <summary>How often a quest returns. See docs/GAME_DESIGN.md section 6.3.</summary>
public sealed record QuestCadence
{
    private const string OncePeriod = "once";

    private QuestCadence(
        CadenceKind kind,
        ImmutableHashSet<DayOfWeek> activeDays,
        DayOfWeek? dueDayOfWeek,
        int? dueDayOfMonth)
    {
        Kind = kind;
        ActiveDays = activeDays;
        DueDayOfWeek = dueDayOfWeek;
        DueDayOfMonth = dueDayOfMonth;
    }

    public CadenceKind Kind { get; }

    /// <summary>Used by the daily kind. Empty means every day.</summary>
    public ImmutableHashSet<DayOfWeek> ActiveDays { get; }

    public DayOfWeek? DueDayOfWeek { get; }

    public int? DueDayOfMonth { get; }

    public static QuestCadence EveryDay() =>
        new(CadenceKind.Daily, [], null, null);

    public static QuestCadence OnDays(params DayOfWeek[] days)
    {
        ArgumentNullException.ThrowIfNull(days);

        if (days.Length == 0)
        {
            throw new ArgumentException("Name at least one day, or use EveryDay.", nameof(days));
        }

        return new QuestCadence(CadenceKind.Daily, [.. days], null, null);
    }

    public static QuestCadence EveryWeek(DayOfWeek dueDay) =>
        new(CadenceKind.Weekly, [], dueDay, null);

    public static QuestCadence EveryMonth(int DayOfMonth)
    {
        if (DayOfMonth is < 1 or > 28)
        {
            throw new ArgumentOutOfRangeException(
                nameof(DayOfMonth),
                DayOfMonth,
                "Use 1 to 28 so that the day exists in every month.");
        }

        return new QuestCadence(CadenceKind.Monthly, [], null, DayOfMonth);
    }

    public static QuestCadence Once() =>
        new(CadenceKind.Once, [], null, null);

    public bool IsActiveOn(DateOnly day) => Kind switch
    {
        CadenceKind.Daily => ActiveDays.IsEmpty || ActiveDays.Contains(day.DayOfWeek),
        CadenceKind.Weekly or CadenceKind.Monthly or CadenceKind.Once => true,
        _ => throw new NotSupportedException($"Unknown cadence kind '{Kind}'.")
    };

    public QuestPeriod PeriodFor(DateOnly day) => Kind switch
    {
        CadenceKind.Daily => new QuestPeriod(day.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)),
        CadenceKind.Weekly => new QuestPeriod(
            WeekStart(day).ToString("'w'yyyy-MM-dd", CultureInfo.InvariantCulture)),
        CadenceKind.Monthly => new QuestPeriod(
            MonthStart(day).ToString("'m'yyyy-MM", CultureInfo.InvariantCulture)),
        CadenceKind.Once => new QuestPeriod(OncePeriod),
        _ => throw new NotSupportedException($"Unknown cadence kind '{Kind}'.")
    };

    public QuestPeriod PreviousPeriod(DateOnly day) => Kind switch
    {
        CadenceKind.Daily => PeriodFor(day.AddDays(-1)),
        CadenceKind.Weekly => PeriodFor(WeekStart(day).AddDays(-7)),
        CadenceKind.Monthly => PeriodFor(MonthStart(day).AddMonths(-1)),
        CadenceKind.Once => new QuestPeriod(OncePeriod),
        _ => throw new NotSupportedException($"Unknown cadence kind '{Kind}'.")
    };

    private DateOnly WeekStart(DateOnly day)
    {
        var dueDay = DueDayOfWeek
            ?? throw new InvalidOperationException("A weekly cadence needs a due day of the week.");

        var back = ((int)day.DayOfWeek - (int)dueDay + 7) % 7;

        return day.AddDays(-back);
    }

    private DateOnly MonthStart(DateOnly day)
    {
        var dueDay = DueDayOfMonth
            ?? throw new InvalidOperationException("A monthly cadence needs a due day of the month.");

        var thisMonth = new DateOnly(day.Year, day.Month, dueDay);

        return day < thisMonth ? thisMonth.AddMonths(-1) : thisMonth;
    }
}
