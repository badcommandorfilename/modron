namespace Modron.Domain.Reputation;

/// <summary>A standing on a reputation track. Names follow World of Warcraft.</summary>
public sealed record Standing(string Id, string Name, int Rank, int PointsToEnter)
{
    public static Standing Neutral { get; } = new("neutral", "Neutral", 0, 0);
    public static Standing Friendly { get; } = new("friendly", "Friendly", 1, 300);
    public static Standing Honored { get; } = new("honored", "Honored", 2, 900);
    public static Standing Revered { get; } = new("revered", "Revered", 3, 2100);
    public static Standing Exalted { get; } = new("exalted", "Exalted", 4, 4500);
}
