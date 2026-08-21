using FluentAssertions;
using Modron.Domain.Time;
using Xunit;

namespace Modron.Domain.Tests.Time;

// Covers the reset hour and time zone rules in docs/GAME_DESIGN.md section 6.3.
public sealed class PartyCalendarTests
{
    private static readonly PartyCalendar Sydney =
        new(TimeZoneInfo.FindSystemTimeZoneById("Australia/Sydney"), ResetHour: 4);

    [Fact]
    public void GivenATimeJustBeforeTheResetHour_WhenTheGameDayIsAsked_ThenItIsStillTheDayBefore()
    {
        var instant = new DateTimeOffset(2026, 3, 10, 3, 59, 0, TimeSpan.FromHours(11));

        Sydney.GameDay(instant).Should().Be(new DateOnly(2026, 3, 9));
    }

    [Fact]
    public void GivenATimeAtTheResetHour_WhenTheGameDayIsAsked_ThenTheNewDayHasBegun()
    {
        var instant = new DateTimeOffset(2026, 3, 10, 4, 0, 0, TimeSpan.FromHours(11));

        Sydney.GameDay(instant).Should().Be(new DateOnly(2026, 3, 10));
    }

    [Fact]
    public void GivenAnInstantInAnotherZone_WhenTheGameDayIsAsked_ThenThePartyZoneDecidesTheDay()
    {
        // 22:00 on 9 March in London is 09:00 on 10 March in Sydney.
        var instant = new DateTimeOffset(2026, 3, 9, 22, 0, 0, TimeSpan.Zero);

        Sydney.GameDay(instant).Should().Be(new DateOnly(2026, 3, 10));
    }

    [Fact]
    public void GivenAResetHourOutsideTheDay_WhenTheCalendarIsCreated_ThenTheCallFails()
    {
        var create = () => new PartyCalendar(TimeZoneInfo.Utc, ResetHour: 24);

        create.Should().Throw<ArgumentOutOfRangeException>();
    }
}
