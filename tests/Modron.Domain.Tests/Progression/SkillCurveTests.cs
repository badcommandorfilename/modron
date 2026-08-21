using FluentAssertions;
using Modron.Domain.Progression;
using Xunit;

namespace Modron.Domain.Tests.Progression;

// Covers GD-03 and GD-04 from docs/GAME_DESIGN.md.
public sealed class SkillCurveTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 100)]
    [InlineData(3, 300)]
    [InlineData(4, 600)]
    [InlineData(5, 1000)]
    [InlineData(10, 4500)]
    public void GivenASkillLevel_WhenTheTotalExperienceIsAsked_ThenItMatchesTheDesignTable(
        int level,
        int expectedTotal)
    {
        SkillCurve.TotalExperienceForLevel(level).Should().Be(expectedTotal);
    }

    [Fact]
    public void GivenASkillAtLevelOneWithNoExperience_WhenFiftyExperienceIsAwarded_ThenItStaysAtLevelOne()
    {
        var start = SkillCurve.Start;

        var result = SkillCurve.Award(start, 50);

        result.Progress.Level.Should().Be(1);
        result.Progress.Experience.Should().Be(50);
        result.LevelsGained.Should().BeEmpty();
    }

    [Fact]
    public void GivenASkillAtLevelOneWithFiftyExperience_WhenFiftyMoreIsAwarded_ThenItReachesLevelTwo()
    {
        var start = SkillCurve.Award(SkillCurve.Start, 50).Progress;

        var result = SkillCurve.Award(start, 50);

        result.Progress.Level.Should().Be(2);
        result.Progress.Experience.Should().Be(100);
        result.LevelsGained.Should().Equal(2);
    }

    [Fact]
    public void GivenASkillAtLevelOne_WhenOneAwardCrossesSeveralThresholds_ThenEveryLevelReachedIsReported()
    {
        var result = SkillCurve.Award(SkillCurve.Start, 1000);

        result.Progress.Level.Should().Be(5);
        result.Progress.Experience.Should().Be(1000);
        result.LevelsGained.Should().Equal(2, 3, 4, 5);
    }

    [Fact]
    public void GivenAnyProgress_WhenExperienceIsAwarded_ThenTheTotalNeverFalls()
    {
        var start = SkillCurve.Award(SkillCurve.Start, 350).Progress;

        var result = SkillCurve.Award(start, 1);

        result.Progress.Experience.Should().BeGreaterThan(start.Experience);
        result.Progress.Level.Should().BeGreaterOrEqualTo(start.Level);
    }

    [Fact]
    public void GivenAnAwardOfZero_WhenItIsApplied_ThenTheCallFails()
    {
        var award = () => SkillCurve.Award(SkillCurve.Start, 0);

        award.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void GivenANegativeAward_WhenItIsApplied_ThenTheCallFails()
    {
        var award = () => SkillCurve.Award(SkillCurve.Start, -10);

        award.Should().Throw<ArgumentOutOfRangeException>();
    }
}
