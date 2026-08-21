using FluentAssertions;
using Modron.Domain.Characters;
using Modron.Domain.Identity;
using Xunit;

namespace Modron.Domain.Tests.Characters;

// Covers GD-16 and GD-17 from docs/GAME_DESIGN.md.
public sealed class CharacterClassTests
{
    private static readonly SkillLineId Cooking = new("cooking");
    private static readonly SkillLineId Ledger = new("ledger");

    [Fact]
    public void GivenTheSeedClasses_WhenTheyAreListed_ThenAllTwelveArchetypesArePresent()
    {
        CharacterClassCatalogue.Seed.Should().HaveCount(12);
    }

    [Fact]
    public void GivenTheSeedClasses_WhenTheyAreListed_ThenEachHoldsARoleAndDuties()
    {
        CharacterClassCatalogue.Seed.Should().AllSatisfy(archetype =>
        {
            archetype.Name.Should().NotBeNullOrWhiteSpace();
            archetype.Role.Should().NotBeNullOrWhiteSpace();
            archetype.Duties.Should().NotBeNullOrWhiteSpace();
            archetype.FavouredSkillLines.Should().NotBeEmpty();
        });
    }

    [Fact]
    public void GivenTheSeedClasses_WhenTheFavouredCountIsCompared_ThenNoClassIsStrongerThanAnother()
    {
        CharacterClassCatalogue.Seed
            .Select(archetype => archetype.FavouredSkillLines.Length)
            .Distinct()
            .Should().HaveCount(1);
    }

    [Fact]
    public void GivenTheShepherdClass_WhenTheFavouredLinesAreRead_ThenCookingIsAmongThem()
    {
        var shepherd = CharacterClassCatalogue.Require(CharacterClassCatalogue.Shepherd);

        shepherd.Favours(Cooking).Should().BeTrue();
        shepherd.Favours(Ledger).Should().BeFalse();
    }

    [Fact]
    public void GivenAnUnknownClass_WhenItIsRequested_ThenTheCallFails()
    {
        var require = () => CharacterClassCatalogue.Require(new CharacterClassId("bard"));

        require.Should().Throw<InvalidOperationException>().WithMessage("*bard*");
    }

    [Fact]
    public void GivenAClass_WhenAFavouredQuestIsRewarded_ThenOneExtraReputationIsGranted()
    {
        var strategist = CharacterClassCatalogue.Require(CharacterClassCatalogue.Strategist);

        strategist.ReputationBonusFor(Ledger).Should().Be(CharacterClassArchetype.FavouredReputationBonus);
    }

    [Fact]
    public void GivenAClass_WhenAnUnfavouredQuestIsRewarded_ThenNoExtraReputationIsGranted()
    {
        var strategist = CharacterClassCatalogue.Require(CharacterClassCatalogue.Strategist);

        strategist.ReputationBonusFor(Cooking).Should().Be(0);
    }
}
