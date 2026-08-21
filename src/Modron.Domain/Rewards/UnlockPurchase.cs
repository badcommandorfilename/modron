using Modron.Domain.Reputation;

namespace Modron.Domain.Rewards;

public sealed record UnlockPurchaseResult(
    UnlockDefinition Unlock,
    TokenWallet Wallet,
    OwnedUnlocks Owned,
    ReputationProgress ReputationAfter);

/// <summary>Buying an unlock. See docs/GAME_DESIGN.md section 8.4.</summary>
public static class UnlockPurchase
{
    public static UnlockPurchaseResult Buy(
        UnlockDefinition definition,
        TokenWallet wallet,
        ReputationProgress track,
        OwnedUnlocks owned,
        ReputationLadder? ladder = null)
    {
        ArgumentNullException.ThrowIfNull(definition);
        ArgumentNullException.ThrowIfNull(wallet);
        ArgumentNullException.ThrowIfNull(track);
        ArgumentNullException.ThrowIfNull(owned);

        var rungs = ladder ?? ReputationLadder.Default;

        if (!definition.Kind.IsRepeatable() && owned.Contains(definition.Id))
        {
            throw new UnlockRefusedException(
                UnlockRefusal.AlreadyOwned,
                $"'{definition.Name}' is already owned and cannot be bought again.");
        }

        var missing = definition.Requires.FirstOrDefault(required => !owned.Contains(required));

        if (missing != default)
        {
            throw new UnlockRefusedException(
                UnlockRefusal.PrerequisiteMissing,
                $"'{definition.Name}' needs '{missing}' first.");
        }

        if (!rungs.HasReached(track, definition.RequiredStanding))
        {
            throw new UnlockRefusedException(
                UnlockRefusal.StandingTooLow,
                $"'{definition.Name}' needs the {definition.RequiredStanding.Name} standing.");
        }

        var held = wallet.Balance(definition.SkillLine);

        if (held < definition.Cost)
        {
            throw new UnlockRefusedException(
                UnlockRefusal.NotEnoughTokens,
                $"'{definition.Name}' costs {definition.Cost} tokens of '{definition.SkillLine}' and only {held} are held.");
        }

        return new UnlockPurchaseResult(
            definition,
            wallet.Spend(definition.SkillLine, definition.Cost),
            owned.Add(definition.Id),
            track);
    }
}
