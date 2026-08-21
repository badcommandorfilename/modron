using FluentAssertions;
using Modron.Domain.Quests;
using Xunit;

namespace Modron.Domain.Tests.Quests;

// Covers GD-06, GD-07 and GD-08 from docs/GAME_DESIGN.md.
public sealed class StreakTests
{
    private static readonly QuestCadence Daily = QuestCadence.EveryDay();

    [Fact]
    public void GivenNoHistory_WhenTheStreakIsRead_ThenItIsZero()
    {
        QuestStreak.None.Length.Should().Be(0);
    }

    [Fact]
    public void GivenNoHistory_WhenAQuestIsCompletedToday_ThenTheStreakIsOne()
    {
        var today = new DateOnly(2026, 3, 10);

        var streak = QuestStreak.None.Advance(Daily, today);

        streak.Length.Should().Be(1);
        streak.LastCompletedPeriod.Should().Be(Daily.PeriodFor(today));
    }

    [Fact]
    public void GivenAQuestCompletedYesterday_WhenItIsCompletedToday_ThenTheStreakRisesByOne()
    {
        var yesterday = new DateOnly(2026, 3, 9);
        var today = new DateOnly(2026, 3, 10);

        var streak = QuestStreak.None.Advance(Daily, yesterday).Advance(Daily, today);

        streak.Length.Should().Be(2);
    }

    [Fact]
    public void GivenAStreakOfSixLastCompletedTwoDaysAgo_WhenTodayIsObserved_ThenTheStreakIsZero()
    {
        var twoDaysAgo = new DateOnly(2026, 3, 8);
        var today = new DateOnly(2026, 3, 10);
        var streak = new QuestStreak(6, Daily.PeriodFor(twoDaysAgo));

        var observed = streak.AsObservedOn(Daily, today);

        observed.Length.Should().Be(0);
    }

    [Fact]
    public void GivenAStreakCompletedYesterday_WhenTodayIsObserved_ThenTheStreakIsKept()
    {
        var yesterday = new DateOnly(2026, 3, 9);
        var today = new DateOnly(2026, 3, 10);
        var streak = new QuestStreak(6, Daily.PeriodFor(yesterday));

        streak.AsObservedOn(Daily, today).Length.Should().Be(6);
    }

    [Fact]
    public void GivenAStreakCompletedToday_WhenTodayIsObserved_ThenTheStreakIsKept()
    {
        var today = new DateOnly(2026, 3, 10);
        var streak = new QuestStreak(6, Daily.PeriodFor(today));

        streak.AsObservedOn(Daily, today).Length.Should().Be(6);
    }

    [Fact]
    public void GivenAQuestAlreadyCompletedInThisPeriod_WhenItIsAdvancedAgain_ThenTheCallFails()
    {
        var today = new DateOnly(2026, 3, 10);
        var streak = QuestStreak.None.Advance(Daily, today);

        var again = () => streak.Advance(Daily, today);

        again.Should().Throw<InvalidOperationException>();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(4, 0)]
    [InlineData(5, 1)]
    [InlineData(9, 1)]
    [InlineData(10, 2)]
    [InlineData(25, 5)]
    [InlineData(100, 5)]
    public void GivenAStreakLength_WhenTheBonusIsAsked_ThenItIsCappedAtFive(int length, int expectedBonus)
    {
        new QuestStreak(length, null).TokenBonus.Should().Be(expectedBonus);
    }
}
