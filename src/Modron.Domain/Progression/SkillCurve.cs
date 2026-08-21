namespace Modron.Domain.Progression;

/// <summary>The skill line curve. See docs/GAME_DESIGN.md section 5.1.</summary>
public static class SkillCurve
{
    public const int CostPerLevel = 100;

    public static LevelProgress Start => LevelProgress.AtStart;

    public static int TotalExperienceForLevel(int level) =>
        LinearCurve.TotalExperienceForLevel(level, CostPerLevel);

    public static AwardResult Award(LevelProgress progress, int experience) =>
        LinearCurve.Award(progress, experience, CostPerLevel);
}
