using System.Collections.Immutable;
using Modron.Domain.Identity;

namespace Modron.Domain.Rewards;

/// <summary>Tokens held per skill line. Tokens of one line never pay for another.</summary>
public sealed record TokenWallet
{
    private TokenWallet(ImmutableDictionary<SkillLineId, int> balances)
    {
        Balances = balances;
    }

    public static TokenWallet Empty { get; } =
        new(ImmutableDictionary<SkillLineId, int>.Empty);

    public ImmutableDictionary<SkillLineId, int> Balances { get; }

    public int Balance(SkillLineId line) => Balances.GetValueOrDefault(line, 0);

    public TokenWallet Grant(SkillLineId line, int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "A grant must be greater than zero.");
        }

        return new TokenWallet(Balances.SetItem(line, Balance(line) + amount));
    }

    public TokenWallet Spend(SkillLineId line, int amount)
    {
        if (amount <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "A cost must be greater than zero.");
        }

        var held = Balance(line);

        if (amount > held)
        {
            throw new InvalidOperationException($"The wallet holds {held} of '{line}' and cannot pay {amount}.");
        }

        return new TokenWallet(Balances.SetItem(line, held - amount));
    }
}
