namespace Modron.Domain.Progression;

/// <summary>The character level curve. See docs/GAME_DESIGN.md section 5.2.</summary>
public static class CharacterCurve
{
    public const int CostPerLevel = 250;

    public static LevelProgress Start => LevelProgress.AtStart;

    public static int TotalExperienceForLevel(int level) =>
        LinearCurve.TotalExperienceForLevel(level, CostPerLevel);

    public static AwardResult Award(LevelProgress progress, int experience) =>
        LinearCurve.Award(progress, experience, CostPerLevel);
}
