using FluentAssertions;
using Modron.Domain.Quests;
using Xunit;

namespace Modron.Domain.Tests.Quests;

// Covers GD-09 and GD-10 from docs/GAME_DESIGN.md.
public sealed class QuestPeriodTests
{
    [Fact]
    public void GivenADailyCadence_WhenTheDayIsResolved_ThenThePeriodIsThatDay()
    {
        var cadence = QuestCadence.EveryDay();

        var period = cadence.PeriodFor(new DateOnly(2026, 3, 10));

        period.Should().Be(new QuestPeriod("2026-03-10"));
    }

    [Fact]
    public void GivenADailyCadence_WhenTwoDaysAreResolved_ThenThePeriodsDiffer()
    {
        var cadence = QuestCadence.EveryDay();

        cadence.PeriodFor(new DateOnly(2026, 3, 10))
            .Should().NotBe(cadence.PeriodFor(new DateOnly(2026, 3, 11)));
    }

    [Fact]
    public void GivenADailyCadenceForSchoolDays_WhenSaturdayIsAsked_ThenTheQuestIsNotActive()
    {
        var cadence = QuestCadence.OnDays(
            DayOfWeek.Monday,
            DayOfWeek.Tuesday,
            DayOfWeek.Wednesday,
            DayOfWeek.Thursday,
            DayOfWeek.Friday);

        cadence.IsActiveOn(new DateOnly(2026, 3, 14)).Should().BeFalse();
        cadence.IsActiveOn(new DateOnly(2026, 3, 13)).Should().BeTrue();
    }

    [Fact]
    public void GivenAWeeklyCadenceOnSaturday_WhenAnyDayOfThatWeekIsResolved_ThenThePeriodIsTheSame()
    {
        var cadence = QuestCadence.EveryWeek(DayOfWeek.Saturday);

        var saturday = cadence.PeriodFor(new DateOnly(2026, 3, 14));
        var wednesday = cadence.PeriodFor(new DateOnly(2026, 3, 18));

        wednesday.Should().Be(saturday);
    }

    [Fact]
    public void GivenAWeeklyCadenceOnSaturday_WhenTheNextSaturdayArrives_ThenThePeriodChanges()
    {
        var cadence = QuestCadence.EveryWeek(DayOfWeek.Saturday);

        var thisWeek = cadence.PeriodFor(new DateOnly(2026, 3, 14));
        var nextWeek = cadence.PeriodFor(new DateOnly(2026, 3, 21));

        nextWeek.Should().NotBe(thisWeek);
    }

    [Fact]
    public void GivenAWeeklyCadenceOnSaturday_WhenTheDayMovesFromFridayToSaturday_ThenThePeriodChanges()
    {
        var cadence = QuestCadence.EveryWeek(DayOfWeek.Saturday);

        var friday = cadence.PeriodFor(new DateOnly(2026, 3, 13));
        var saturday = cadence.PeriodFor(new DateOnly(2026, 3, 14));

        saturday.Should().NotBe(friday);
    }

    [Fact]
    public void GivenAMonthlyCadence_WhenTwoDaysInOneMonthAreResolved_ThenThePeriodIsTheSame()
    {
        var cadence = QuestCadence.EveryMonth(DayOfMonth: 1);

        var early = cadence.PeriodFor(new DateOnly(2026, 3, 2));
        var late = cadence.PeriodFor(new DateOnly(2026, 3, 28));

        late.Should().Be(early);
    }

    [Fact]
    public void GivenAMonthlyCadence_WhenTheMonthChanges_ThenThePeriodChanges()
    {
        var cadence = QuestCadence.EveryMonth(DayOfMonth: 1);

        cadence.PeriodFor(new DateOnly(2026, 3, 28))
            .Should().NotBe(cadence.PeriodFor(new DateOnly(2026, 4, 1)));
    }

    [Fact]
    public void GivenACadenceOfOnce_WhenAnyDayIsResolved_ThenThePeriodNeverChanges()
    {
        var cadence = QuestCadence.Once();

        cadence.PeriodFor(new DateOnly(2026, 3, 10))
            .Should().Be(cadence.PeriodFor(new DateOnly(2027, 9, 1)));
    }

    [Fact]
    public void GivenADailyCadence_WhenThePreviousPeriodIsAsked_ThenItIsTheDayBefore()
    {
        var cadence = QuestCadence.EveryDay();

        var previous = cadence.PreviousPeriod(new DateOnly(2026, 3, 10));

        previous.Should().Be(cadence.PeriodFor(new DateOnly(2026, 3, 9)));
    }

    [Fact]
    public void GivenAWeeklyCadence_WhenThePreviousPeriodIsAsked_ThenItIsTheWeekBefore()
    {
        var cadence = QuestCadence.EveryWeek(DayOfWeek.Saturday);

        var previous = cadence.PreviousPeriod(new DateOnly(2026, 3, 18));

        previous.Should().Be(cadence.PeriodFor(new DateOnly(2026, 3, 11)));
    }

    [Fact]
    public void GivenAMonthlyDayThatIsTooLarge_WhenTheCadenceIsCreated_ThenTheCallFails()
    {
        var create = () => QuestCadence.EveryMonth(DayOfMonth: 32);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }
}
