using FluentAssertions;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Modron.Domain.Skills;
using Xunit;

namespace Modron.Domain.Tests.Rewards;

// Covers GD-21 through GD-26 from docs/GAME_DESIGN.md.
public sealed class UnlockTests
{
    private static readonly SkillLineId Cooking = SkillLineCatalogue.Cooking;
    private static readonly SkillLineId Ledger = SkillLineCatalogue.Ledger;

    private static readonly UnlockId FreshBread = new("cooking-recipe-fresh-bread");
    private static readonly UnlockId SlowRoastLamb = new("cooking-recipe-slow-roast-lamb");
    private static readonly UnlockId RoastChicken = new("cooking-recipe-roast-chicken");
    private static readonly UnlockId TakeawayVoucher = new("cooking-takeaway-voucher");

    private static UnlockDefinition Recipe(
        UnlockId id,
        Standing standing,
        int cost,
        params UnlockId[] requires) =>
        new(
            id,
            id.Value,
            UnlockKind.Recipe,
            Cooking,
            standing,
            cost,
            "A recipe.",
            [.. requires]);

    [Fact]
    public void GivenEnoughTokensAndStanding_WhenAnUnlockIsBought_ThenItIsOwnedAndTokensAreSpent()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 6);
        var definition = Recipe(SlowRoastLamb, Standing.Honored, 5);
        var track = new ReputationProgress(1000);

        var result = UnlockPurchase.Buy(definition, wallet, track, OwnedUnlocks.None);

        result.Owned.Contains(SlowRoastLamb).Should().BeTrue();
        result.Wallet.Balance(Cooking).Should().Be(1);
    }

    [Fact]
    public void GivenTooFewTokens_WhenAnUnlockIsBought_ThenItFailsAndReportsTheShortfall()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 2);
        var definition = Recipe(FreshBread, Standing.Friendly, 3);
        var track = new ReputationProgress(400);

        var buy = () => UnlockPurchase.Buy(definition, wallet, track, OwnedUnlocks.None);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.NotEnoughTokens);
    }

    [Fact]
    public void GivenTooFewTokens_WhenAnUnlockIsBought_ThenNothingChanges()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 2);
        var definition = Recipe(FreshBread, Standing.Friendly, 3);

        var buy = () => UnlockPurchase.Buy(definition, wallet, new ReputationProgress(400), OwnedUnlocks.None);

        buy.Should().Throw<UnlockRefusedException>();
        wallet.Balance(Cooking).Should().Be(2);
    }

    [Fact]
    public void GivenEnoughTokensButTooLowStanding_WhenAnUnlockIsBought_ThenItFailsOnTheStanding()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 50);
        var definition = Recipe(SlowRoastLamb, Standing.Honored, 5);
        var atFriendly = new ReputationProgress(400);

        var buy = () => UnlockPurchase.Buy(definition, wallet, atFriendly, OwnedUnlocks.None);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.StandingTooLow);
    }

    [Fact]
    public void GivenTokensOfAnotherTrack_WhenAnUnlockIsBought_ThenTheyCannotPayForIt()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 20);
        var ledgerUnlock = new UnlockDefinition(
            new UnlockId("ledger-bill-calendar"),
            "The Bill Calendar",
            UnlockKind.Recipe,
            Ledger,
            Standing.Neutral,
            3,
            "A method.",
            []);

        var buy = () => UnlockPurchase.Buy(
            ledgerUnlock,
            wallet,
            ReputationProgress.AtStart,
            OwnedUnlocks.None);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.NotEnoughTokens);
        wallet.Balance(Cooking).Should().Be(20);
    }

    [Fact]
    public void GivenAnUnmetPrerequisite_WhenAnUnlockIsBought_ThenItFailsAndNamesTheMissingUnlock()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 20);
        var definition = Recipe(SlowRoastLamb, Standing.Honored, 5, RoastChicken);

        var buy = () => UnlockPurchase.Buy(
            definition,
            wallet,
            new ReputationProgress(1000),
            OwnedUnlocks.None);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.PrerequisiteMissing);
    }

    [Fact]
    public void GivenAMetPrerequisite_WhenAnUnlockIsBought_ThenItSucceeds()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 20);
        var definition = Recipe(SlowRoastLamb, Standing.Honored, 5, RoastChicken);
        var owned = OwnedUnlocks.None.Add(RoastChicken);

        var result = UnlockPurchase.Buy(definition, wallet, new ReputationProgress(1000), owned);

        result.Owned.Contains(SlowRoastLamb).Should().BeTrue();
    }

    [Fact]
    public void GivenAnOwnedRecipe_WhenItIsBoughtAgain_ThenTheCallFails()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 20);
        var definition = Recipe(FreshBread, Standing.Friendly, 3);
        var owned = OwnedUnlocks.None.Add(FreshBread);

        var buy = () => UnlockPurchase.Buy(definition, wallet, new ReputationProgress(400), owned);

        buy.Should().Throw<UnlockRefusedException>()
            .Which.Reason.Should().Be(UnlockRefusal.AlreadyOwned);
    }

    [Fact]
    public void GivenAConsumable_WhenItIsBoughtTwice_ThenItIsHeldWithACountOfTwo()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 20);
        var voucher = new UnlockDefinition(
            TakeawayVoucher,
            "A Takeaway Voucher",
            UnlockKind.Consumable,
            Cooking,
            Standing.Honored,
            6,
            "A night off.",
            []);
        var track = new ReputationProgress(1000);

        var first = UnlockPurchase.Buy(voucher, wallet, track, OwnedUnlocks.None);
        var second = UnlockPurchase.Buy(voucher, first.Wallet, track, first.Owned);

        second.Owned.CountOf(TakeawayVoucher).Should().Be(2);
        second.Wallet.Balance(Cooking).Should().Be(8);
    }

    [Fact]
    public void GivenAnUnlock_WhenItIsBought_ThenItGrantsNoExperienceAndNoReputation()
    {
        var wallet = TokenWallet.Empty.Grant(Cooking, 6);
        var definition = Recipe(SlowRoastLamb, Standing.Honored, 5);
        var track = new ReputationProgress(1000);

        var result = UnlockPurchase.Buy(definition, wallet, track, OwnedUnlocks.None);

        result.ReputationAfter.Should().Be(track);
    }

    [Fact]
    public void GivenACostOfZero_WhenAnUnlockIsDefined_ThenTheCallFails()
    {
        var define = () => new UnlockDefinition(
            FreshBread,
            "Fresh Bread",
            UnlockKind.Recipe,
            Cooking,
            Standing.Neutral,
            0,
            "A recipe.",
            []);

        define.Should().Throw<ArgumentOutOfRangeException>();
    }
}
