namespace Modron.Domain.Progression;

/// <summary>Level and accumulated experience on one track.</summary>
public sealed record LevelProgress(int Level, int Experience)
{
    public static LevelProgress AtStart { get; } = new(1, 0);
}
