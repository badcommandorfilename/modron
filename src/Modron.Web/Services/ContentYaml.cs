using System.Collections.Immutable;
using System.Globalization;
using Modron.Domain.Characters;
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
    UnlocksOwned,
    DelegatedCount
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
    string? RewardTitle,
    LifeStage? DelegatedTo = null,
    SkillLineId? RewardGuild = null)
{
    /// <summary>Where reward tokens land: the named guild, else the trigger's own.</summary>
    public SkillLineId? TokenGuild => RewardGuild ?? SkillLine;
}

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

/// <summary>A common household task for the guided quest path. See 9.7a.</summary>
public sealed record QuestTemplate(
    string Id,
    string Name,
    string TaskGoal,
    SkillLineId SkillLine,
    string Cadence,
    string Tier,
    string Icon);

/// <summary>The reward numbers behind a tier name. See GAME_DESIGN.md 9.6.</summary>
public sealed record QuestTier(string Name, int Experience, int Reputation, int Tokens)
{
    public static QuestTier Standard { get; } = new("standard", 50, 25, 1);

    public static QuestTier Elite { get; } = new("elite", 120, 80, 3);

    public static QuestTier ByName(string? name) =>
        string.Equals(name, "elite", StringComparison.OrdinalIgnoreCase) ? Elite : Standard;
}

/// <summary>
/// One quest on the starting board: a template reference plus this household's
/// overrides. Every field but Id, Template and AssignTo is optional.
/// </summary>
public sealed record SeedQuest(
    string Id,
    string Template,
    string AssignTo,
    string? Name,
    string? TaskGoal,
    string? Cadence,
    ImmutableArray<DayOfWeek> ActiveDays,
    DayOfWeek? DueDay,
    int? DueDayOfMonth,
    int? Experience,
    int? Reputation,
    int? Tokens,
    SkillLineId? CareCreditTo,
    TimeOnly? BonusUntil,
    string? Icon);

/// <summary>Parses the content files under content/, embedded at build.</summary>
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

    public static ImmutableArray<QuestTemplate> ParseTemplates(string yaml)
    {
        var file = Yaml.Deserialize<TemplatesFile>(yaml);

        if (file?.Templates is null || file.Templates.Count == 0)
        {
            throw new InvalidOperationException("quest-templates.yaml holds no templates.");
        }

        return [.. file.Templates.Select(ToTemplate)];
    }

    public static ImmutableArray<SeedQuest> ParseSeedQuests(string yaml)
    {
        var file = Yaml.Deserialize<SeedQuestsFile>(yaml);

        if (file?.Quests is null || file.Quests.Count == 0)
        {
            throw new InvalidOperationException("seed-quests.yaml holds no quests.");
        }

        return [.. file.Quests.Select(ToSeedQuest)];
    }

    private static SeedQuest ToSeedQuest(SeedQuestEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id)
            || string.IsNullOrWhiteSpace(entry.Template)
            || string.IsNullOrWhiteSpace(entry.AssignTo))
        {
            throw new InvalidOperationException(
                $"Seed quest '{entry.Id ?? entry.Template}' needs an id, a template and an assignTo.");
        }

        return new SeedQuest(
            entry.Id,
            entry.Template,
            entry.AssignTo,
            entry.Name,
            entry.TaskGoal,
            entry.Cadence,
            [.. (entry.ActiveDays ?? []).Select(day => ParseDay(day, entry.Id))],
            entry.DueDay is null ? null : ParseDay(entry.DueDay, entry.Id),
            entry.DueDayOfMonth,
            entry.Experience,
            entry.Reputation,
            entry.Tokens,
            string.IsNullOrWhiteSpace(entry.CareCreditTo) ? null : new SkillLineId(entry.CareCreditTo),
            ParseTime(entry.BonusUntil, entry.Id),
            entry.Icon);
    }

    private static DayOfWeek ParseDay(string day, string id) =>
        Enum.TryParse<DayOfWeek>(day, ignoreCase: true, out var parsed)
            ? parsed
            : throw new InvalidOperationException($"Seed quest '{id}' names an unknown day '{day}'.");

    private static TimeOnly? ParseTime(string? time, string id)
    {
        if (string.IsNullOrWhiteSpace(time))
        {
            return null;
        }

        return TimeOnly.TryParse(time, CultureInfo.InvariantCulture, out var parsed)
            ? parsed
            : throw new InvalidOperationException($"Seed quest '{id}' has an unreadable time '{time}'.");
    }

    private static QuestTemplate ToTemplate(TemplateEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.Id) || string.IsNullOrWhiteSpace(entry.Name)
            || string.IsNullOrWhiteSpace(entry.TaskGoal) || string.IsNullOrWhiteSpace(entry.SkillLine))
        {
            throw new InvalidOperationException($"Template '{entry.Id ?? entry.Name}' is missing a required field.");
        }

        return new QuestTemplate(
            entry.Id,
            entry.Name,
            entry.TaskGoal,
            new SkillLineId(entry.SkillLine),
            entry.Cadence ?? "once",
            entry.Tier ?? "standard",
            entry.Icon ?? "chest");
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
            entry.Reward?.Title,
            ParseRecipient(entry.Trigger.To, entry.Id),
            string.IsNullOrWhiteSpace(entry.Reward?.Guild) ? null : new SkillLineId(entry.Reward.Guild));
    }

    /// <summary>"anyone" is null: any recipient counts. Otherwise a life stage.
    /// </summary>
    private static LifeStage? ParseRecipient(string? to, string id)
    {
        if (string.IsNullOrWhiteSpace(to) || to.Equals("anyone", StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        return Enum.TryParse<LifeStage>(to, ignoreCase: true, out var stage)
            ? stage
            : throw new InvalidOperationException($"Achievement '{id}' names an unknown recipient '{to}'.");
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
        public string? To { get; set; }
    }

    private sealed class RewardEntry
    {
        public int? Tokens { get; set; }
        public string? Title { get; set; }
        public string? Guild { get; set; }
    }

    private sealed class LootFile
    {
        public List<LootEntry>? Loot { get; set; }
    }

    private sealed class TemplatesFile
    {
        public List<TemplateEntry>? Templates { get; set; }
    }

    private sealed class TemplateEntry
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public string? TaskGoal { get; set; }
        public string? SkillLine { get; set; }
        public string? Cadence { get; set; }
        public string? Tier { get; set; }
        public string? Icon { get; set; }
    }

    private sealed class SeedQuestsFile
    {
        public List<SeedQuestEntry>? Quests { get; set; }
    }

    private sealed class SeedQuestEntry
    {
        public string? Id { get; set; }
        public string? Template { get; set; }
        public string? AssignTo { get; set; }
        public string? Name { get; set; }
        public string? TaskGoal { get; set; }
        public string? Cadence { get; set; }
        public List<string>? ActiveDays { get; set; }
        public string? DueDay { get; set; }
        public int? DueDayOfMonth { get; set; }
        public int? Experience { get; set; }
        public int? Reputation { get; set; }
        public int? Tokens { get; set; }
        public string? CareCreditTo { get; set; }
        public string? BonusUntil { get; set; }
        public string? Icon { get; set; }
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
