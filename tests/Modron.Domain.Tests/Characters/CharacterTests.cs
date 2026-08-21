using FluentAssertions;
using Modron.Domain.Characters;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Xunit;

namespace Modron.Domain.Tests.Characters;

// Covers GD-01, GD-02, GD-05, GD-15, GD-18 and GD-22 from docs/GAME_DESIGN.md.
public sealed class CharacterTests
{
    private static readonly SkillLineId Cooking = new("cooking");
    private static readonly SkillLineId Housekeeping = new("housekeeping");
    private static readonly SkillLineId[] SkillLines = [Cooking, Housekeeping];

    private static readonly UnlockDefinition SlowRoastLamb = new(
        new UnlockId("cooking-recipe-slow-roast-lamb"),
        "Recipe: Slow Roast Lamb",
        UnlockKind.Recipe,
        Cooking,
        Standing.Honored,
        5,
        "Four hours at a low temperature.",
        []);

    private static Character NewAdult(string name = "Bren") =>
        Character.Create(
            name,
            CharacterClassCatalogue.Shepherd,
            LifeStage.Adult,
            PartyRole.Leader,
            SkillLines);

    [Fact]
    public void GivenANewParty_WhenACharacterIsCreated_ThenItStartsAtLevelOneWithNothingEarned()
    {
        var character = NewAdult();

        character.Name.Should().Be("Bren");
        character.Class.Should().Be(CharacterClassCatalogue.Shepherd);
        character.LifeStage.Should().Be(LifeStage.Adult);
        character.Level.Should().Be(1);
        character.Experience.Should().Be(0);
        character.LinkedAccount.Should().BeNull();
    }

    [Fact]
    public void GivenANewCharacter_WhenTheTracksAreRead_ThenEveryTrackIsAtNeutralWithNoTokens()
    {
        var character = NewAdult();

        character.ReputationPoints(Cooking).Should().Be(0);
        character.StandingOn(Cooking).Should().Be(Standing.Neutral);
        character.TokenBalance(Cooking).Should().Be(0);
        character.Unlocks.Counts.Should().BeEmpty();
    }

    [Fact]
    public void GivenANewCharacter_WhenTheSkillsAreRead_ThenEverySkillLineIsAtLevelOne()
    {
        var character = NewAdult();

        character.Skills.Should().HaveCount(2);
        character.SkillLevel(Cooking).Should().Be(1);
        character.SkillLevel(Housekeeping).Should().Be(1);
        character.SkillExperience(Cooking).Should().Be(0);
    }

    [Fact]
    public void GivenACharacter_WhenExperienceIsAwardedToASkill_ThenTheCharacterExperienceRisesByTheSameAmount()
    {
        var character = NewAdult();

        var result = character.AwardSkillExperience(Cooking, 50);

        result.Character.SkillExperience(Cooking).Should().Be(50);
        result.Character.Experience.Should().Be(50);
        result.Character.SkillExperience(Housekeeping).Should().Be(0);
    }

    [Fact]
    public void GivenACookingSkillAtLevelOne_WhenEnoughMealsAreCooked_ThenTheSkillReachesLevelTwo()
    {
        var character = NewAdult();

        var afterFirst = character.AwardSkillExperience(Cooking, 50).Character;
        var afterSecond = afterFirst.AwardSkillExperience(Cooking, 50);

        afterSecond.Character.SkillLevel(Cooking).Should().Be(2);
        afterSecond.SkillLevelsGained.Should().Equal(2);
    }

    [Fact]
    public void GivenACharacter_WhenExperienceIsAwardedToAnUnknownSkill_ThenTheCallFails()
    {
        var character = NewAdult();

        var award = () => character.AwardSkillExperience(new SkillLineId("fishing"), 50);

        award.Should().Throw<InvalidOperationException>()
            .WithMessage("*fishing*");
    }

    [Fact]
    public void GivenACharacter_WhenReputationIsAwarded_ThenTheTrackRises()
    {
        var character = NewAdult().AwardReputation(Cooking, 25).Character;

        character.ReputationPoints(Cooking).Should().Be(25);
        character.ReputationPoints(Housekeeping).Should().Be(0);
    }

    [Fact]
    public void GivenACharacterJustBelowFriendly_WhenReputationIsAwarded_ThenTheNewStandingIsReported()
    {
        var character = NewAdult().AwardReputation(Cooking, 290).Character;

        var result = character.AwardReputation(Cooking, 25);

        result.StandingsGained.Should().Equal(Standing.Friendly);
        result.Character.StandingOn(Cooking).Should().Be(Standing.Friendly);
    }

    [Fact]
    public void GivenACharacter_WhenTokensAreGranted_ThenTheBalanceRisesOnThatTrackOnly()
    {
        var character = NewAdult().GrantTokens(Cooking, 2);

        character.TokenBalance(Cooking).Should().Be(2);
        character.TokenBalance(Housekeeping).Should().Be(0);
    }

    [Fact]
    public void GivenEnoughTokensAndStanding_WhenAnUnlockIsBought_ThenItIsOwnedAndTokensAreSpent()
    {
        var character = NewAdult()
            .AwardReputation(Cooking, 1000).Character
            .GrantTokens(Cooking, 6);

        var afterPurchase = character.BuyUnlock(SlowRoastLamb);

        afterPurchase.Owns(SlowRoastLamb.Id).Should().BeTrue();
        afterPurchase.TokenBalance(Cooking).Should().Be(1);
    }

    [Fact]
    public void GivenTooFewTokens_WhenAnUnlockIsBought_ThenTheCallFailsAndNothingChanges()
    {
        var character = NewAdult()
            .AwardReputation(Cooking, 1000).Character
            .GrantTokens(Cooking, 2);

        var buy = () => character.BuyUnlock(SlowRoastLamb);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.NotEnoughTokens);
        character.TokenBalance(Cooking).Should().Be(2);
        character.Owns(SlowRoastLamb.Id).Should().BeFalse();
    }

    [Fact]
    public void GivenATrackBelowTheRequiredStanding_WhenAnUnlockIsBought_ThenTheCallFails()
    {
        var character = NewAdult().GrantTokens(Cooking, 50);

        var buy = () => character.BuyUnlock(SlowRoastLamb);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.StandingTooLow);
    }

    [Fact]
    public void GivenTokensOfOneTrack_WhenAnUnlockOfAnotherTrackIsBought_ThenTheCallFails()
    {
        var housekeepingUnlock = new UnlockDefinition(
            new UnlockId("housekeeping-right-tools"),
            "The Right Tools",
            UnlockKind.Component,
            Housekeeping,
            Standing.Neutral,
            4,
            "A component.",
            []);
        var character = NewAdult().GrantTokens(Cooking, 50);

        var buy = () => character.BuyUnlock(housekeepingUnlock);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.NotEnoughTokens);
        character.TokenBalance(Cooking).Should().Be(50);
    }

    [Fact]
    public void GivenACharacterWithTheInfantLifeStage_WhenItIsAskedWhetherItCanAct_ThenTheAnswerIsNo()
    {
        var infant = Character.Create(
            "Son",
            CharacterClassCatalogue.Paragon,
            LifeStage.Infant,
            PartyRole.Member,
            SkillLines);

        infant.CanAct.Should().BeFalse();
        infant.Class.Should().Be(CharacterClassCatalogue.Paragon);
    }

    [Fact]
    public void GivenAnAdultCharacter_WhenItIsAskedWhetherItCanAct_ThenTheAnswerIsYes()
    {
        NewAdult().CanAct.Should().BeTrue();
    }

    [Fact]
    public void GivenACharacterWithEarnedProgress_WhenTheClassIsChanged_ThenNothingEarnedIsLost()
    {
        var character = NewAdult()
            .AwardSkillExperience(Cooking, 400).Character
            .AwardReputation(Cooking, 950).Character
            .GrantTokens(Cooking, 7)
            .AwardTitle("Iron Chef");

        var changed = character.ChangeClass(CharacterClassCatalogue.Artisan);

        changed.Class.Should().Be(CharacterClassCatalogue.Artisan);
        changed.Experience.Should().Be(character.Experience);
        changed.Level.Should().Be(character.Level);
        changed.ReputationPoints(Cooking).Should().Be(950);
        changed.StandingOn(Cooking).Should().Be(Standing.Honored);
        changed.TokenBalance(Cooking).Should().Be(7);
        changed.SkillExperience(Cooking).Should().Be(400);
        changed.Titles.Should().Equal("Iron Chef");
    }

    [Fact]
    public void GivenAChildWithEarnedProgress_WhenTheLifeStageBecomesAdult_ThenNothingEarnedIsLost()
    {
        var child = Character.Create(
                "Daughter",
                CharacterClassCatalogue.Seer,
                LifeStage.Child,
                PartyRole.Member,
                SkillLines)
            .AwardSkillExperience(Housekeeping, 600).Character
            .AwardReputation(Housekeeping, 400).Character
            .GrantTokens(Housekeeping, 3)
            .AwardTitle("Tidy Room Champion");

        var grown = child.ChangeLifeStage(LifeStage.Adult);

        grown.LifeStage.Should().Be(LifeStage.Adult);
        grown.UsesSimpleBoard.Should().BeFalse();
        grown.Class.Should().Be(CharacterClassCatalogue.Seer);
        grown.Experience.Should().Be(child.Experience);
        grown.ReputationPoints(Housekeeping).Should().Be(400);
        grown.TokenBalance(Housekeeping).Should().Be(3);
        grown.Titles.Should().Equal("Tidy Room Champion");
    }

    [Fact]
    public void GivenAnEmptyName_WhenACharacterIsCreated_ThenTheCallFails()
    {
        var create = () => Character.Create(
            "  ",
            CharacterClassCatalogue.Warden,
            LifeStage.Adult,
            PartyRole.Member,
            SkillLines);

        create.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void GivenNoSkillLines_WhenACharacterIsCreated_ThenTheCallFails()
    {
        var create = () => Character.Create(
            "Bren",
            CharacterClassCatalogue.Warden,
            LifeStage.Adult,
            PartyRole.Member,
            []);

        create.Should().Throw<ArgumentException>();
    }
}
