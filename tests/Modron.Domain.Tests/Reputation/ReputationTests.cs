using FluentAssertions;
using Modron.Domain.Reputation;
using Xunit;

namespace Modron.Domain.Tests.Reputation;

// Covers GD-19 and GD-20 from docs/GAME_DESIGN.md.
public sealed class ReputationTests
{
    [Theory]
    [InlineData(0, "Neutral")]
    [InlineData(299, "Neutral")]
    [InlineData(300, "Friendly")]
    [InlineData(899, "Friendly")]
    [InlineData(900, "Honored")]
    [InlineData(2099, "Honored")]
    [InlineData(2100, "Revered")]
    [InlineData(4499, "Revered")]
    [InlineData(4500, "Exalted")]
    [InlineData(99999, "Exalted")]
    public void GivenAPointTotal_WhenTheStandingIsAsked_ThenItMatchesTheDesignTable(
        int points,
        string expectedStanding)
    {
        ReputationLadder.Default.StandingFor(points).Name.Should().Be(expectedStanding);
    }

    [Fact]
    public void GivenANewTrack_WhenTheStandingIsRead_ThenItIsNeutralWithNoPoints()
    {
        var progress = ReputationProgress.AtStart;

        progress.Points.Should().Be(0);
        ReputationLadder.Default.StandingFor(progress.Points).Should().Be(Standing.Neutral);
    }

    [Fact]
    public void GivenATrackAtNeutral_WhenTwelveDailiesAreCompleted_ThenTheTrackReachesFriendly()
    {
        var progress = ReputationProgress.AtStart;

        for (var day = 0; day < 12; day++)
        {
            progress = ReputationLadder.Default.Award(progress, 25).Progress;
        }

        progress.Points.Should().Be(300);
        ReputationLadder.Default.StandingFor(progress.Points).Should().Be(Standing.Friendly);
    }

    [Fact]
    public void GivenATrackJustBelowFriendly_WhenTheAwardCrossesTheThreshold_ThenTheNewStandingIsReported()
    {
        var progress = new ReputationProgress(290);

        var result = ReputationLadder.Default.Award(progress, 25);

        result.StandingsGained.Should().Equal(Standing.Friendly);
    }

    [Fact]
    public void GivenATrackWellBelowHonored_WhenALargeAwardCrossesTwoThresholds_ThenBothAreReported()
    {
        var result = ReputationLadder.Default.Award(ReputationProgress.AtStart, 1000);

        result.StandingsGained.Should().Equal(Standing.Friendly, Standing.Honored);
    }

    [Fact]
    public void GivenAnAwardWithinAStanding_WhenItIsApplied_ThenNoNewStandingIsReported()
    {
        var result = ReputationLadder.Default.Award(new ReputationProgress(100), 25);

        result.StandingsGained.Should().BeEmpty();
        result.Progress.Points.Should().Be(125);
    }

    [Fact]
    public void GivenAnyTrack_WhenReputationIsAwarded_ThenThePointsNeverFall()
    {
        var start = new ReputationProgress(2000);

        var result = ReputationLadder.Default.Award(start, 1);

        result.Progress.Points.Should().BeGreaterThan(start.Points);
    }

    [Fact]
    public void GivenAnAwardOfZero_WhenItIsApplied_ThenTheCallFails()
    {
        var award = () => ReputationLadder.Default.Award(ReputationProgress.AtStart, 0);

        award.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void GivenTwoStandings_WhenTheyAreCompared_ThenTheHigherStandingIsGreater()
    {
        Standing.Exalted.Rank.Should().BeGreaterThan(Standing.Revered.Rank);
        Standing.Neutral.Rank.Should().BeLessThan(Standing.Friendly.Rank);
    }

    [Fact]
    public void GivenAStandingRequirement_WhenTheTrackIsBelowIt_ThenTheRequirementIsNotMet()
    {
        var atFriendly = new ReputationProgress(400);

        ReputationLadder.Default.HasReached(atFriendly, Standing.Honored).Should().BeFalse();
        ReputationLadder.Default.HasReached(atFriendly, Standing.Friendly).Should().BeTrue();
        ReputationLadder.Default.HasReached(atFriendly, Standing.Neutral).Should().BeTrue();
    }
}
