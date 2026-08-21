namespace Modron.Domain.Rewards;

public enum UnlockRefusal
{
    NotEnoughTokens,
    StandingTooLow,
    PrerequisiteMissing,
    AlreadyOwned
}

/// <summary>Raised when an unlock cannot be bought. Always names the reason.</summary>
public sealed class UnlockRefusedException : InvalidOperationException
{
    public UnlockRefusedException(UnlockRefusal reason, string message)
        : base(message)
    {
        Reason = reason;
    }

    public UnlockRefusal Reason { get; }
}
