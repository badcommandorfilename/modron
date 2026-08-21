using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Modron.Web.Services;

public enum AchievementTriggerKind
{
    SkillStreak,
    QuestStreak,
    SkillCount,
    QuestCount,
    SkillLevel,
    CharacterLevel,
    Standing,
    UnlocksOwned
}

/// <summary>A long-term goal. See docs/GAME_DESIGN.md section 7.</summary>
public sealed record AchievementDefinition(
    string Id,
    string Name,
    string Description,
    AchievementTriggerKind Kind,
    SkillLineId? SkillLine,
    string? QuestKey,
    int Value,
    Standing? RequiredStanding,
    int RewardTokens,
    string? RewardTitle);

public enum LootRarity
{
    Common,
    Rare,
    Epic,
    Unique
}

/// <summary>A trophy from quest loot. Grants nothing, proudly. See section 6.8.</summary>
public sealed record LootItem(
    string Id,
    string Name,
    LootRarity Rarity,
    SkillLineId? Guild,
    string Flavour);

/// <summary>Parses content/achievements.yaml and content/loot.yaml fetched from the server.</summary>
public static class ContentYaml
{
    private static readonly IDeserializer Yaml = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .IgnoreUnmatchedProperties()
        .Build();

    public static ImmutableArray<AchievementDefinition> ParseAchievements(string yaml)
    {
        var file = Yaml.Deserialize<AchievementsFile>(yaml);

        if (file?.Achievements is null || file.Achievements.Count == 0)
        {
            throw new InvalidOperationException("achievements.yaml holds no achievements.");
        }

        return [.. file.Achievements.Select(ToAchievement)];
    }

    public static ImmutableArray<LootItem> ParseLoot(string yaml)
    {
        var file = Yaml.Deserialize<LootFile>(yaml);

        if (file?.Loot is null || file.Loot.Count == 0)
        {
            throw new InvalidOperationException("loot.yaml holds no items.");
        }

        return [.. file.Loot.Select(ToLootItem)];
    }

    private static AchievementDefinition ToAchievement(AchievementEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id) || entry.Trigger is null)
        {
            throw new InvalidOperationException($"Achievement '{entry.Id ?? entry.Name}' is missing its id or trigger.");
        }

        if (!Enum.TryParse<AchievementTriggerKind>(entry.Trigger.Kind, ignoreCase: true, out var kind))
        {
            throw new InvalidOperationException($"Achievement '{entry.Id}' has an unknown trigger kind '{entry.Trigger.Kind}'.");
        }

        return new AchievementDefinition(
            entry.Id,
            entry.Name ?? entry.Id,
            entry.Description ?? string.Empty,
            kind,
            string.IsNullOrWhiteSpace(entry.Trigger.SkillLine) ? null : new SkillLineId(entry.Trigger.SkillLine),
            entry.Trigger.QuestKey,
            entry.Trigger.Value ?? 0,
            ParseStanding(entry.Trigger.Standing, entry.Id),
            entry.Reward?.Tokens ?? 0,
            entry.Reward?.Title);
    }

    private static LootItem ToLootItem(LootEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Name))
        {
            throw new InvalidOperationException($"Loot '{entry.Id ?? entry.Name}' is missing its id or name.");
        }

        if (!Enum.TryParse<LootRarity>(entry.Rarity, ignoreCase: true, out var rarity))
        {
            throw new InvalidOperationException($"Loot '{entry.Id}' has an unknown rarity '{entry.Rarity}'.");
        }

        return new LootItem(
            entry.Id,
            entry.Name,
            rarity,
            string.IsNullOrWhiteSpace(entry.Guild) ? null : new SkillLineId(entry.Guild),
            entry.Flavour ?? string.Empty);
    }

    private static Standing? ParseStanding(string? standing, string id)
    {
        if (string.IsNullOrWhiteSpace(standing))
        {
            return null;
        }

        return ReputationLadder.Default.Standings
                .FirstOrDefault(candidate => candidate.Id.Equals(standing, StringComparison.OrdinalIgnoreCase))
            ?? throw new InvalidOperationException($"Achievement '{id}' names an unknown standing '{standing}'.");
    }

    private sealed class AchievementsFile
    {
        public List<AchievementEntry>? Achievements { get; set; }
    }

    private sealed class AchievementEntry
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Description { get; set; }
        public TriggerEntry? Trigger { get; set; }
        public RewardEntry? Reward { get; set; }
    }

    private sealed class TriggerEntry
    {
        public string? Kind { get; set; }
        public string? SkillLine { get; set; }
        public string? QuestKey { get; set; }
        public int? Value { get; set; }
        public string? Standing { get; set; }
    }

    private sealed class RewardEntry
    {
        public int? Tokens { get; set; }
        public string? Title { get; set; }
    }

    private sealed class LootFile
    {
        public List<LootEntry>? Loot { get; set; }
    }

    private sealed class LootEntry
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? Rarity { get; set; }
        public string? Guild { get; set; }
        public string? Flavour { get; set; }
    }
}
