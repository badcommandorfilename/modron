using System.Collections.Immutable;

namespace Modron.Domain.Progression;

/// <summary>Applies a linear level curve. Shared by the skill and character curves.</summary>
internal static class LinearCurve
{
    internal static int TotalExperienceForLevel(int level, int costPerLevel)
    {
        if (level < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(level), level, "A level starts at 1.");
        }

        return costPerLevel * level * (level - 1) / 2;
    }

    internal static AwardResult Award(LevelProgress progress, int experience, int costPerLevel)
    {
        ArgumentNullException.ThrowIfNull(progress);

        if (experience <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(experience),
                experience,
                "An award must be greater than zero.");
        }

        var total = progress.Experience + experience;
        var level = progress.Level;
        var gained = ImmutableArray.CreateBuilder<int>();

        while (total >= TotalExperienceForLevel(level + 1, costPerLevel))
        {
            level++;
            gained.Add(level);
        }

        return new AwardResult(new LevelProgress(level, total), gained.ToImmutable());
    }
}
