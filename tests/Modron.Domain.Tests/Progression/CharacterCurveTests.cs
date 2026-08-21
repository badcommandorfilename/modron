using FluentAssertions;
using Modron.Domain.Progression;
using Xunit;

namespace Modron.Domain.Tests.Progression;

// Covers the character level curve in docs/GAME_DESIGN.md section 5.2.
public sealed class CharacterCurveTests
{
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 250)]
    [InlineData(3, 750)]
    [InlineData(4, 1500)]
    [InlineData(5, 2500)]
    public void GivenACharacterLevel_WhenTheTotalExperienceIsAsked_ThenItMatchesTheDesignTable(
        int level,
        int expectedTotal)
    {
        CharacterCurve.TotalExperienceForLevel(level).Should().Be(expectedTotal);
    }

    [Fact]
    public void GivenANewCharacter_WhenTwoHundredAndFiftyExperienceIsAwarded_ThenItReachesLevelTwo()
    {
        var result = CharacterCurve.Award(CharacterCurve.Start, 250);

        result.Progress.Level.Should().Be(2);
        result.LevelsGained.Should().Equal(2);
    }

    [Fact]
    public void GivenACharacterCurve_WhenTheSameExperienceIsAwardedAsToASkill_ThenTheCharacterLevelsMoreSlowly()
    {
        var skill = SkillCurve.Award(SkillCurve.Start, 1000);
        var character = CharacterCurve.Award(CharacterCurve.Start, 1000);

        character.Progress.Level.Should().BeLessThan(skill.Progress.Level);
    }
}
