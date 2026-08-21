using System.Collections.Immutable;
using Modron.Domain.Characters;
using Modron.Domain.Identity;
using Modron.Domain.Quests;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Modron.Domain.Skills;

namespace Modron.Web.Services;

/// <summary>One quest on the board of a character for today.</summary>
public sealed record BoardEntry(QuestDefinition Quest, QuestStreak Streak, bool CompletedThisPeriod);

/// <summary>Everything a completion granted, for the reward panel. See GAME_DESIGN.md 6.5-6.9.</summary>
public sealed record CompletionResult(
    string QuestName,
    string ActorName,
    string SubjectName,
    string SkillLineName,
    int Experience,
    int Reputation,
    int FavouredBonus,
    int Tokens,
    int StreakBonus,
    int StreakLength,
    string TokenName,
    ImmutableArray<int> SkillLevelsGained,
    ImmutableArray<int> CharacterLevelsGained,
    ImmutableArray<Standing> StandingsGained,
    ImmutableArray<UnlockDefinition> NewlyAffordable,
    string? CareCreditSkillName,
    int BoostExperience,
    int BoostTokens,
    LootItem? Loot,
    ImmutableArray<AchievementDefinition> AchievementsAwarded,
    int PreparedTokens,
    int AboveAndBeyondExperience,
    int AboveAndBeyondTokens,
    int ProficiencyReputation,
    int ClassPointsAvailable);

/// <summary>Display settings for one character. Never changes a reward rule. See 9.8.</summary>
public sealed record CharacterSettings(string Theme)
{
    public static CharacterSettings Default { get; } = new("light");
}

/// <summary>Proof that a consumable was spent, for the household to honour.</summary>
public sealed record ConsumableUseRecord(string CharacterName, string UnlockName, DateTime When);

public sealed record ActiveBoost(SkillLineId Guild, DateTime Until);

public sealed record TrophyStack(LootItem Item, int Count);

public enum UnlockAvailability
{
    Owned,
    Affordable,
    TokensShort,
    StandingTooLow
}

/// <summary>An unlock and its state for one character. No unlock is ever hidden. See 9.6.</summary>
public sealed record UnlockView(
    UnlockDefinition Unlock,
    UnlockAvailability State,
    int TokensShort,
    ImmutableArray<string> MissingPrerequisites,
    int OwnedCount);

public sealed record ReminderEntry(QuestDefinition Quest, string CharacterName, bool IsLate);

public enum TrackerUrgency
{
    WindowPassed,
    ExpiringSoon,
    WindowOpen,
    Anytime
}

/// <summary>One open quest on the roster tracker, ordered by urgency. See 9.1.</summary>
public sealed record TrackerEntry(QuestDefinition Quest, TimeSpan? Remaining, TrackerUrgency Urgency);

/// <summary>
/// The in-memory party, seeded with the household from docs/CUSTOMER.md.
/// Holds the state that the API and Firestore will hold later.
/// </summary>
public sealed class PartyState
{
    private readonly List<Character> characters = [];
    private readonly List<QuestDefinition> quests = [];
    private readonly Dictionary<QuestDefinitionId, QuestStreak> streaks = [];
    private readonly Dictionary<QuestDefinitionId, string> questKeys = [];
    private readonly Dictionary<CharacterId, CharacterSettings> characterSettings = [];
    private readonly Dictionary<SkillLineId, DateTime> boosts = [];
    private readonly Dictionary<CharacterId, Dictionary<string, int>> trophies = [];
    private readonly Dictionary<(CharacterId Character, SkillLineId Line), int> completionsBySkill = [];
    private readonly Dictionary<(CharacterId Character, string Key), int> completionsByQuest = [];
    private readonly Dictionary<(CharacterId Character, SkillLineId Line), int> bestStreakBySkill = [];
    private readonly Dictionary<(CharacterId Character, string Key), int> bestStreakByQuest = [];
    private readonly Dictionary<CharacterId, HashSet<string>> awardedAchievements = [];
    private readonly List<AchievementDefinition> achievements = [];
    private readonly List<ConsumableUseRecord> consumableUses = [];
    private readonly ImmutableArray<LootItem> lootTable;
    private readonly Random random;

    public PartyState(
        IEnumerable<AchievementDefinition>? achievementCatalogue = null,
        IEnumerable<LootItem>? lootCatalogue = null,
        IEnumerable<QuestTemplate>? templateCatalogue = null,
        Random? random = null)
    {
        achievements.AddRange(achievementCatalogue ?? []);
        lootTable = [.. lootCatalogue ?? []];
        Templates = [.. templateCatalogue ?? []];
        this.random = random ?? Random.Shared;

        var bren = Character.Create("Bren", CharacterClassCatalogue.Shepherd, LifeStage.Adult, PartyRole.Leader, SkillLineCatalogue.SeedIds);
        var daughter = Character.Create("Wren", CharacterClassCatalogue.Seer, LifeStage.Child, PartyRole.Member, SkillLineCatalogue.SeedIds);
        var son = Character.Create("Tam", CharacterClassCatalogue.Paragon, LifeStage.Infant, PartyRole.Member, SkillLineCatalogue.SeedIds);
        var father = Character.Create("Aldric", CharacterClassCatalogue.Sentinel, LifeStage.Elder, PartyRole.Member, SkillLineCatalogue.SeedIds);

        characters.AddRange([bren, daughter, son, father]);
        LeaderId = bren.Id;

        SeedQuests(bren.Id, daughter.Id, son.Id, father.Id);
    }

    public event Action? Changed;

    public ImmutableArray<QuestTemplate> Templates { get; }

    /// <summary>A prefilled starting point for the guided quest form. See 9.7a.</summary>
    public QuestTemplate? Draft { get; private set; }

    public void StartDraft(QuestTemplate template)
    {
        Draft = template;
        Changed?.Invoke();
    }

    public QuestTemplate? TakeDraft()
    {
        var draft = Draft;
        Draft = null;

        return draft;
    }

    public CharacterId LeaderId { get; }

    public CharacterId? SelectedId { get; private set; }

    public IReadOnlyList<Character> Characters => characters;

    public Character Leader => CharacterById(LeaderId);

    public Character? Selected => SelectedId is { } id ? CharacterById(id) : null;

    public DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public void SelectCharacter(CharacterId id)
    {
        SelectedId = id;
        Changed?.Invoke();
    }

    public void ClearSelection()
    {
        SelectedId = null;
        Changed?.Invoke();
    }

    public Character CharacterById(CharacterId id) =>
        characters.First(character => character.Id == id);

    public Character CreateCharacter(string name, CharacterClassId characterClass, LifeStage lifeStage)
    {
        var created = Character.Create(name, characterClass, lifeStage, PartyRole.Member, SkillLineCatalogue.SeedIds);
        characters.Add(created);
        Changed?.Invoke();

        return created;
    }

    /// <summary>The board for a day. Observing applies the miss rule; see CUS-08.
    /// A completed Once quest has retired and does not appear; nor does an archived one.</summary>
    public IReadOnlyList<BoardEntry> BoardFor(CharacterId id)
    {
        var day = Today;

        return quests
            .Where(quest => !quest.IsRetired && quest.AssignedTo == id && quest.Cadence.IsActiveOn(day))
            .Select(quest => EntryFor(quest, day))
            .Where(entry => !(entry.Quest.Cadence.Kind == CadenceKind.Once && entry.CompletedThisPeriod))
            .ToList();
    }

    /// <summary>The shared board of unassigned quests. See GAME_DESIGN.md 6.9.</summary>
    public IReadOnlyList<BoardEntry> PickupBoard()
    {
        var day = Today;

        return quests
            .Where(quest => !quest.IsRetired && quest.IsPickup && quest.Cadence.IsActiveOn(day))
            .Select(quest => EntryFor(quest, day))
            .Where(entry => !entry.CompletedThisPeriod)
            .ToList();
    }

    /// <summary>Retired Once quests for the character plus the shared board. See 6.3.</summary>
    public IReadOnlyList<QuestDefinition> RetiredOnceQuests(CharacterId id) =>
        [.. quests.Where(quest =>
            !quest.IsRetired
            && quest.Cadence.Kind == CadenceKind.Once
            && (quest.AssignedTo == id || quest.IsPickup)
            && StreakOf(quest.Id).IsCompletedFor(quest.Cadence.PeriodFor(Today)))];

    /// <summary>Puts a retired Once quest back on its board. The taxes return every year.</summary>
    public void Reactivate(QuestDefinitionId questId)
    {
        streaks.Remove(questId);
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------
    // Quest management, the leader's console. See GAME_DESIGN.md 9.7a.
    // ------------------------------------------------------------------

    /// <summary>Every definition, live and dormant, for the management screen.</summary>
    public IReadOnlyList<QuestDefinition> AllQuests => quests;

    /// <summary>A quest switched off creates no new instance and keeps its history. See GD-36.</summary>
    public void SetQuestActive(QuestDefinitionId questId, bool active)
    {
        ReplaceQuest(quests.First(quest => quest.Id == questId) with { IsRetired = !active });
        Changed?.Invoke();
    }

    public void UpdateRewards(QuestDefinitionId questId, int experience, int reputation, int tokens)
    {
        if (experience <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experience), experience, "A quest must grant experience.");
        }

        ReplaceQuest(quests.First(quest => quest.Id == questId) with
        {
            ExperienceReward = experience,
            ReputationReward = reputation,
            TokenReward = tokens
        });
        Changed?.Invoke();
    }

    /// <summary>Hands the quest to another character's board. Changes no reward. See GD-37.</summary>
    public void Delegate(QuestDefinitionId questId, CharacterId to)
    {
        var target = CharacterById(to);

        if (!target.CanAct)
        {
            throw new InvalidOperationException($"'{target.Name}' cannot act and cannot take on work.");
        }

        ReplaceQuest(quests.First(quest => quest.Id == questId) with { AssignedTo = to });
        Changed?.Invoke();
    }

    private void ReplaceQuest(QuestDefinition updated)
    {
        var index = quests.FindIndex(quest => quest.Id == updated.Id);
        quests[index] = updated;
    }

    /// <summary>True when every quest on the character's own board is complete today.</summary>
    public bool OwnBoardClear(CharacterId id) =>
        BoardFor(id).All(entry => entry.CompletedThisPeriod);

    /// <summary>Open quests for the roster tracker, most urgent first. See GAME_DESIGN.md 9.1.</summary>
    public IReadOnlyList<TrackerEntry> TrackerFor(CharacterId id) =>
        [.. BoardFor(id)
            .Where(entry => !entry.CompletedThisPeriod)
            .Select(entry => ToTrackerEntry(entry.Quest))
            .OrderBy(entry => entry.Remaining ?? TimeSpan.MaxValue)];

    /// <summary>Open pick-up quests for the tracker's optional section.</summary>
    public IReadOnlyList<TrackerEntry> PickupTracker() =>
        [.. PickupBoard().Select(entry => ToTrackerEntry(entry.Quest))];

    private TrackerEntry ToTrackerEntry(QuestDefinition quest)
    {
        TimeSpan? remaining = quest.BonusUntil is { } bonusUntil
            ? Today.ToDateTime(bonusUntil) - DateTime.Now
            : null;

        var urgency = remaining switch
        {
            null => TrackerUrgency.Anytime,
            { } passed when passed <= TimeSpan.Zero => TrackerUrgency.WindowPassed,
            { } soon when soon <= TimeSpan.FromHours(2) => TrackerUrgency.ExpiringSoon,
            _ => TrackerUrgency.WindowOpen
        };

        return new TrackerEntry(quest, remaining, urgency);
    }

    private BoardEntry EntryFor(QuestDefinition quest, DateOnly day)
    {
        var observed = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);
        streaks[quest.Id] = observed;

        return new BoardEntry(quest, observed, observed.IsCompletedFor(quest.Cadence.PeriodFor(day)));
    }

    public int OpenQuestCount(CharacterId id) =>
        BoardFor(id).Count(entry => !entry.CompletedThisPeriod);

    /// <summary>Completion, per GAME_DESIGN.md 6.5-6.9. A pick-up quest rewards whoever takes it.</summary>
    public CompletionResult Complete(QuestDefinitionId questId)
    {
        var quest = quests.First(definition => definition.Id == questId);
        var subject = quest.AssignedTo is { } assigned
            ? CharacterById(assigned)
            : Selected is { CanAct: true } taker ? taker : Leader;
        var actor = subject.CanAct ? subject : Leader;
        var day = Today;
        var period = quest.Cadence.PeriodFor(day);
        var streak = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);

        if (streak.IsCompletedFor(period))
        {
            throw new InvalidOperationException($"'{quest.Name}' is already complete for this period.");
        }

        // The Above and Beyond check must run before this completion changes the board.
        var aboveAndBeyond = quest.IsPickup && OwnBoardClear(subject.Id);
        var affordableBefore = AffordableUnlocks(subject);

        var advanced = streak.Advance(quest.Cadence, day);
        streaks[quest.Id] = advanced;
        RecordCounters(subject.Id, quest, advanced.Length);

        var favouredBonus = ClassFavours(subject.Class, quest.SkillLine) ? 1 : 0;
        var proficiencyReputation = ProficiencyReputation(subject, quest.SkillLine);
        var boosted = BoostFor(quest.SkillLine) is not null;
        var boostExperience = boosted ? (int)Math.Ceiling(quest.ExperienceReward * 0.25) : 0;
        var boostTokens = boosted ? 1 : 0;
        var preparedTokens = quest.BonusUntil is { } bonusUntil
            && TimeOnly.FromDateTime(DateTime.Now) <= bonusUntil ? 1 : 0;
        var aboveAndBeyondExperience = aboveAndBeyond ? (int)Math.Ceiling(quest.ExperienceReward * 0.5) : 0;
        var aboveAndBeyondTokens = aboveAndBeyond ? 1 : 0;

        var experience = quest.ExperienceReward + boostExperience + aboveAndBeyondExperience;
        var awarded = subject.AwardSkillExperience(quest.SkillLine, experience);
        var reputed = awarded.Character.AwardReputation(
            quest.SkillLine, quest.ReputationReward + favouredBonus + proficiencyReputation);
        var tokens = quest.TokenReward + advanced.TokenBonus + boostTokens + preparedTokens + aboveAndBeyondTokens;
        var updatedSubject = reputed.Character.GrantTokens(quest.SkillLine, tokens);
        Replace(updatedSubject);

        string? careCreditSkillName = null;

        if (actor.Id != subject.Id && quest.CareCreditTo is { } careLine)
        {
            var caredActor = CharacterById(actor.Id)
                .AwardSkillExperience(careLine, quest.ExperienceReward).Character
                .AwardReputation(careLine, quest.ReputationReward).Character;
            Replace(caredActor);
            careCreditSkillName = GameContent.SkillLineName(careLine);
        }

        var loot = RollLoot(subject.Id, quest.SkillLine, advanced.Length, ProficiencyLootBonus(updatedSubject, quest.SkillLine));
        var achievementsAwarded = EvaluateAchievements(subject.Id);

        var affordableAfter = AffordableUnlocks(CharacterById(subject.Id));
        var newlyAffordable = affordableAfter
            .Where(unlock => affordableBefore.All(before => before.Id != unlock.Id))
            .ToImmutableArray();

        Changed?.Invoke();

        return new CompletionResult(
            quest.Name,
            actor.Name,
            subject.Name,
            GameContent.SkillLineName(quest.SkillLine),
            quest.ExperienceReward,
            quest.ReputationReward,
            favouredBonus,
            tokens,
            advanced.TokenBonus,
            advanced.Length,
            tokens == 1 ? GameContent.TrackFor(quest.SkillLine).TokenName : GameContent.TrackFor(quest.SkillLine).TokenPlural,
            awarded.SkillLevelsGained,
            awarded.CharacterLevelsGained,
            reputed.StandingsGained,
            newlyAffordable,
            careCreditSkillName,
            boostExperience,
            boostTokens,
            loot,
            achievementsAwarded,
            preparedTokens,
            aboveAndBeyondExperience,
            aboveAndBeyondTokens,
            proficiencyReputation,
            CharacterById(subject.Id).UnspentClassPoints);
    }

    // ------------------------------------------------------------------
    // Multiclassing. See GAME_DESIGN.md section 3.6.
    // ------------------------------------------------------------------

    public void SpendClassPoint(CharacterId id, CharacterClassId characterClass)
    {
        Replace(CharacterById(id).SpendClassPoint(characterClass));
        Changed?.Invoke();
    }

    /// <summary>Extra loot chance from class levels that favour the line. Capped at 10. See GD-35.</summary>
    public int ProficiencyLootBonus(Character character, SkillLineId line) =>
        Math.Min(10, CharacterClassCatalogue.Seed
            .Where(archetype => archetype.FavouredSkillLines.Contains(line))
            .Sum(archetype => character.ClassLevel(archetype.Id)));

    /// <summary>One extra reputation per five favouring class levels. See 3.6.</summary>
    public int ProficiencyReputation(Character character, SkillLineId line) =>
        CharacterClassCatalogue.Seed
            .Where(archetype => archetype.FavouredSkillLines.Contains(line))
            .Sum(archetype => character.ClassLevel(archetype.Id)) / 5;

    /// <summary>Every unlock of a track in one of four states. See GAME_DESIGN.md 9.6.</summary>
    public IReadOnlyList<UnlockView> QuartermasterTab(CharacterId id, SkillLineId line)
    {
        var character = CharacterById(id);

        return GameContent.Unlocks
            .Where(unlock => unlock.SkillLine == line)
            .OrderBy(unlock => unlock.RequiredStanding.Rank)
            .ThenBy(unlock => unlock.Cost)
            .Select(unlock => ViewOf(character, unlock))
            .ToList();
    }

    /// <summary>Buys an unlock. Throws UnlockRefusedException with the reason. See CUS-21.</summary>
    public UnlockDefinition BuyUnlock(CharacterId id, UnlockId unlockId)
    {
        var character = CharacterById(id);
        var definition = GameContent.Unlocks.First(unlock => unlock.Id == unlockId);

        Replace(character.BuyUnlock(definition));
        EvaluateAchievements(id);
        Changed?.Invoke();

        return definition;
    }

    // ------------------------------------------------------------------
    // Display settings. A setting never changes a reward rule. See 9.8.
    // ------------------------------------------------------------------

    public CharacterSettings SettingsFor(CharacterId id) =>
        characterSettings.GetValueOrDefault(id, CharacterSettings.Default);

    public string ThemeClass =>
        Selected is { } selected && SettingsFor(selected.Id).Theme == "dark" ? "theme-dark" : "";

    public void SetTheme(CharacterId id, string theme)
    {
        characterSettings[id] = SettingsFor(id) with { Theme = theme };
        Changed?.Invoke();
    }

    // ------------------------------------------------------------------
    // Authoring. Any member may write a quest or an achievement. See 9.7.
    // ------------------------------------------------------------------

    public QuestDefinition CreateQuest(
        string name,
        string taskGoal,
        CharacterId? assignedTo,
        SkillLineId skillLine,
        QuestCadence cadence,
        int experience,
        int reputation,
        int tokens,
        SkillLineId? careCreditTo,
        string? iconKey,
        TimeOnly? bonusUntil)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        if (experience <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(experience), experience, "A quest must grant experience.");
        }

        var definition = new QuestDefinition(
            QuestDefinitionId.New(), name.Trim(), taskGoal.Trim(), assignedTo, skillLine,
            cadence, experience, reputation, tokens, careCreditTo, iconKey, bonusUntil);
        quests.Add(definition);
        Changed?.Invoke();

        return definition;
    }

    public IReadOnlyList<AchievementDefinition> Achievements => achievements;

    public IReadOnlyList<QuestDefinition> Quests => quests;

    public string? QuestKeyOf(QuestDefinitionId id) => questKeys.GetValueOrDefault(id);

    public AchievementDefinition CreateAchievement(AchievementDefinition definition)
    {
        if (achievements.Any(existing => existing.Id == definition.Id))
        {
            throw new InvalidOperationException($"An achievement with the id '{definition.Id}' already exists.");
        }

        achievements.Add(definition);
        Changed?.Invoke();

        return definition;
    }

    public bool IsAwarded(CharacterId id, string achievementId) =>
        awardedAchievements.TryGetValue(id, out var set) && set.Contains(achievementId);

    // ------------------------------------------------------------------
    // Inventory: consumables, boosts and trophies. See 6.7, 6.8 and 9.9.
    // ------------------------------------------------------------------

    public IReadOnlyList<ConsumableUseRecord> ConsumableUses => consumableUses;

    public IReadOnlyList<TrophyStack> TrophiesOf(CharacterId id) =>
        trophies.TryGetValue(id, out var bag)
            ? [.. bag.Select(pair => new TrophyStack(lootTable.First(item => item.Id == pair.Key), pair.Value))
                .OrderByDescending(stack => stack.Item.Rarity)]
            : [];

    public ActiveBoost? BoostFor(SkillLineId guild) =>
        boosts.TryGetValue(guild, out var until) && until > DateTime.Now
            ? new ActiveBoost(guild, until)
            : null;

    public IReadOnlyList<ActiveBoost> ActiveBoosts() =>
        [.. GameContent.Tracks
            .Select(track => BoostFor(track.SkillLine))
            .OfType<ActiveBoost>()];

    /// <summary>Spends one consumable. A guild banner starts its 24 hour boost. See 6.7.</summary>
    public string UseConsumable(CharacterId id, UnlockId unlockId)
    {
        var character = CharacterById(id);
        var definition = GameContent.Unlocks.First(unlock => unlock.Id == unlockId);

        Replace(character with { Unlocks = character.Unlocks.Consume(unlockId) });
        consumableUses.Add(new ConsumableUseRecord(character.Name, definition.Name, DateTime.Now));

        string message;

        if (GameContent.BoostGuild(unlockId) is { } guild)
        {
            // A second banner extends the flight rather than stacking.
            var from = BoostFor(guild)?.Until ?? DateTime.Now;
            boosts[guild] = from.AddHours(24);
            var track = GameContent.TrackFor(guild);
            message = $"{definition.Name} flies! For 24 hours, {track.TrackName} quests grant +1 {track.TokenName} and +25% experience.";
        }
        else
        {
            message = $"{definition.Name} spent. The household honours it.";
        }

        Changed?.Invoke();

        return message;
    }

    // ------------------------------------------------------------------
    // Achievements engine. See GAME_DESIGN.md section 7.
    // ------------------------------------------------------------------

    private ImmutableArray<AchievementDefinition> EvaluateAchievements(CharacterId id)
    {
        var character = CharacterById(id);
        var set = awardedAchievements.TryGetValue(id, out var existing)
            ? existing
            : awardedAchievements[id] = [];
        var newlyAwarded = ImmutableArray.CreateBuilder<AchievementDefinition>();

        foreach (var achievement in achievements.Where(candidate => !set.Contains(candidate.Id)))
        {
            if (!IsTriggerMet(character, achievement))
            {
                continue;
            }

            set.Add(achievement.Id);

            // A goal grants a title and tokens, never experience or reputation.
            var rewarded = CharacterById(id);

            if (achievement.RewardTokens > 0 && achievement.SkillLine is { } guild)
            {
                rewarded = rewarded.GrantTokens(guild, achievement.RewardTokens);
            }

            if (!string.IsNullOrWhiteSpace(achievement.RewardTitle))
            {
                rewarded = rewarded.AwardTitle(achievement.RewardTitle);
            }

            Replace(rewarded);
            newlyAwarded.Add(achievement);
        }

        return newlyAwarded.ToImmutable();
    }

    private bool IsTriggerMet(Character character, AchievementDefinition achievement) => achievement.Kind switch
    {
        AchievementTriggerKind.SkillLevel => achievement.SkillLine is { } line
            && character.SkillLevel(line) >= achievement.Value,
        AchievementTriggerKind.CharacterLevel => character.Level >= achievement.Value,
        AchievementTriggerKind.Standing => achievement.SkillLine is { } line
            && achievement.RequiredStanding is { } standing
            && character.StandingOn(line).Rank >= standing.Rank,
        AchievementTriggerKind.UnlocksOwned => achievement.SkillLine is { } line
            && GameContent.Unlocks.Count(unlock => unlock.SkillLine == line && character.Owns(unlock.Id)) >= achievement.Value,
        AchievementTriggerKind.SkillCount => achievement.SkillLine is { } line
            && completionsBySkill.GetValueOrDefault((character.Id, line)) >= achievement.Value,
        AchievementTriggerKind.SkillStreak => achievement.SkillLine is { } line
            && bestStreakBySkill.GetValueOrDefault((character.Id, line)) >= achievement.Value,
        AchievementTriggerKind.QuestCount => achievement.QuestKey is { } key
            && completionsByQuest.GetValueOrDefault((character.Id, key)) >= achievement.Value,
        AchievementTriggerKind.QuestStreak => achievement.QuestKey is { } key
            && bestStreakByQuest.GetValueOrDefault((character.Id, key)) >= achievement.Value,
        _ => false
    };

    private void RecordCounters(CharacterId id, QuestDefinition quest, int streakLength)
    {
        var key = questKeys.GetValueOrDefault(quest.Id, quest.Id.ToString());

        completionsBySkill[(id, quest.SkillLine)] = completionsBySkill.GetValueOrDefault((id, quest.SkillLine)) + 1;
        completionsByQuest[(id, key)] = completionsByQuest.GetValueOrDefault((id, key)) + 1;
        bestStreakBySkill[(id, quest.SkillLine)] = Math.Max(bestStreakBySkill.GetValueOrDefault((id, quest.SkillLine)), streakLength);
        bestStreakByQuest[(id, key)] = Math.Max(bestStreakByQuest.GetValueOrDefault((id, key)), streakLength);
    }

    // ------------------------------------------------------------------
    // Quest loot. Chance rises with the streak. See 6.8.
    // ------------------------------------------------------------------

    private LootItem? RollLoot(CharacterId id, SkillLineId guild, int streakLength, int proficiencyBonus)
    {
        if (lootTable.IsDefaultOrEmpty)
        {
            return null;
        }

        var chance = Math.Min(5 + 3 * streakLength, 40) + proficiencyBonus;

        if (random.Next(100) >= chance)
        {
            return null;
        }

        var rarity = random.Next(100) switch
        {
            < 60 => LootRarity.Common,
            < 90 => LootRarity.Rare,
            < 99 => LootRarity.Epic,
            _ => LootRarity.Unique
        };

        var bag = trophies.TryGetValue(id, out var existing) ? existing : trophies[id] = [];

        var pool = LootPool(guild, rarity, bag);

        // A unique is found once per character; a second draw becomes epic.
        if (pool.Count == 0 && rarity == LootRarity.Unique)
        {
            pool = LootPool(guild, LootRarity.Epic, bag);
        }

        if (pool.Count == 0)
        {
            return null;
        }

        var item = pool[random.Next(pool.Count)];
        bag[item.Id] = bag.GetValueOrDefault(item.Id) + 1;

        return item;
    }

    private List<LootItem> LootPool(SkillLineId guild, LootRarity rarity, Dictionary<string, int> bag) =>
        [.. lootTable.Where(item =>
            item.Rarity == rarity
            && (item.Guild is null || item.Guild == guild)
            && (item.Rarity != LootRarity.Unique || !bag.ContainsKey(item.Id)))];

    /// <summary>Due and late quests for the whole party. See CUS-15.</summary>
    public IReadOnlyList<ReminderEntry> Reminders()
    {
        var day = Today;
        var entries = new List<ReminderEntry>();

        foreach (var quest in quests)
        {
            // Pick-ups are optional heroics, Once quests have no period, archived quests are dormant.
            if (quest.AssignedTo is not { } owner
                || quest.IsRetired
                || quest.Cadence.Kind == CadenceKind.Once
                || !quest.Cadence.IsActiveOn(day))
            {
                continue;
            }

            var observed = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);

            if (observed.IsCompletedFor(quest.Cadence.PeriodFor(day)))
            {
                continue;
            }

            var name = CharacterById(owner).Name;
            entries.Add(new ReminderEntry(quest, name, IsLate(quest.Cadence, day)));
        }

        return entries;
    }

    public bool ClassFavours(CharacterClassId characterClass, SkillLineId line) =>
        CharacterClassCatalogue.Seed
            .First(archetype => archetype.Id == characterClass)
            .FavouredSkillLines.Contains(line);

    public CharacterClassArchetype ArchetypeOf(CharacterClassId characterClass) =>
        CharacterClassCatalogue.Seed.First(archetype => archetype.Id == characterClass);

    private UnlockView ViewOf(Character character, UnlockDefinition unlock)
    {
        var owned = character.Owns(unlock.Id) && !unlock.Kind.IsRepeatable();
        var standingReached = ReputationLadder.Default.HasReached(
            new ReputationProgress(character.ReputationPoints(unlock.SkillLine)),
            unlock.RequiredStanding);
        var held = character.TokenBalance(unlock.SkillLine);
        var missing = unlock.Requires
            .Where(required => !character.Owns(required))
            .Select(required => GameContent.Unlocks.First(candidate => candidate.Id == required).Name)
            .ToImmutableArray();

        var state = owned ? UnlockAvailability.Owned
            : !standingReached ? UnlockAvailability.StandingTooLow
            : held < unlock.Cost ? UnlockAvailability.TokensShort
            : UnlockAvailability.Affordable;

        return new UnlockView(
            unlock,
            state,
            Math.Max(unlock.Cost - held, 0),
            missing,
            character.Unlocks.CountOf(unlock.Id));
    }

    private ImmutableArray<UnlockDefinition> AffordableUnlocks(Character character) =>
        [.. GameContent.Unlocks
            .Where(unlock => ViewOf(character, unlock) is
            {
                State: UnlockAvailability.Affordable,
                MissingPrerequisites.Length: 0
            })];

    private static bool IsLate(QuestCadence cadence, DateOnly day) => cadence.Kind switch
    {
        // A weekly or monthly quest is late once its due day has passed inside the period.
        CadenceKind.Weekly => cadence.DueDayOfWeek is { } due && day.DayOfWeek != due,
        CadenceKind.Monthly => cadence.DueDayOfMonth is { } due && day.Day != due,
        _ => false
    };

    /// <summary>Open quests whose bonus window is still open, for the roster. See 6.6.</summary>
    public IReadOnlyList<(QuestDefinition Quest, string CharacterName, TimeSpan Remaining)> BonusWindowsToday()
    {
        var day = Today;
        var now = DateTime.Now;

        return [.. quests
            .Where(quest => !quest.IsRetired && quest.BonusUntil is not null && quest.AssignedTo is not null && quest.Cadence.IsActiveOn(day))
            .Where(quest => !StreakOf(quest.Id).IsCompletedFor(quest.Cadence.PeriodFor(day)))
            .Select(quest => (
                quest,
                CharacterById(quest.AssignedTo!.Value).Name,
                day.ToDateTime(quest.BonusUntil!.Value) - now))
            .Where(entry => entry.Item3 > TimeSpan.Zero)
            .OrderBy(entry => entry.Item3)];
    }

    private QuestStreak StreakOf(QuestDefinitionId id) =>
        streaks.TryGetValue(id, out var streak) ? streak : QuestStreak.None;

    private void Replace(Character updated)
    {
        var index = characters.FindIndex(character => character.Id == updated.Id);
        characters[index] = updated;
    }

    private void SeedQuests(CharacterId leader, CharacterId child, CharacterId infant, CharacterId elder)
    {
        // Mirrored from content/quests/seed-quests.yaml. Keys link seed achievements to quests.
        void Add(string key, QuestDefinition definition)
        {
            quests.Add(definition);
            questKeys[definition.Id] = key;
        }

        Add("quest-lunchboxes", Quest("Marching Rations", "Pack each lunchbox: sandwich, fruit, snack, filled water bottle", leader,
            SkillLineCatalogue.Provisioning, QuestCadence.OnDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
            50, 25, 1, null, "lunchbox", new TimeOnly(8, 30)));
        Add("quest-evening-meal", Quest("Supper for the Company", "Decide tonight's dinner, defrost and prep ingredients, cook and serve", leader,
            SkillLineCatalogue.Cooking, QuestCadence.EveryDay(), 60, 25, 2, null, "cooking-pot", new TimeOnly(19, 30)));
        Add("quest-dishes", Quest("Scouring the Cauldrons", "Wash, dry and put away all dishes; wipe down the sink", leader,
            SkillLineCatalogue.Housekeeping, QuestCadence.EveryDay(), 40, 25, 1, null, "dishes"));
        Add("quest-medication-bren", Quest("The Daily Draught", "Take your medication with a glass of water", leader,
            SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 30, 25, 1, null, "potion", new TimeOnly(21, 0)));
        Add("quest-homework", Quest("The Apprentice's Lesson", "Sit with her and finish today's homework sheet together", leader,
            SkillLineCatalogue.Scholar, QuestCadence.OnDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
            50, 25, 1, SkillLineCatalogue.Scholar, "book"));
        Add("quest-groceries", Quest("Provisioning the Expedition", "Buy everything on the standing grocery list", leader,
            SkillLineCatalogue.Provisioning, QuestCadence.EveryWeek(DayOfWeek.Saturday), 120, 90, 3, null, "basket"));
        Add("quest-nappies-formula", Quest("Supplies for the Youngest", "Check remaining nappies, formula, zinc cream; buy whatever is low", leader,
            SkillLineCatalogue.Provisioning, QuestCadence.EveryWeek(DayOfWeek.Saturday), 80, 60, 2, null, "bottle"));
        Add("quest-waiting-email", Quest("The Unopened Correspondence", "Reply to every email that has waited longer than a day", leader,
            SkillLineCatalogue.Ledger, QuestCadence.EveryWeek(DayOfWeek.Monday), 100, 90, 3, null, "scroll"));
        Add("quest-bills", Quest("Settling the Accounts", "Pay every bill in the folder and file the receipts", leader,
            SkillLineCatalogue.Ledger, QuestCadence.EveryMonth(1), 200, 180, 5, null, "coins"));
        Add("quest-prescription", Quest("Restocking the Apothecary", "Order the repeat prescription and book collection at the pharmacy", leader,
            SkillLineCatalogue.Apothecary, QuestCadence.EveryMonth(1), 150, 150, 4, null, "mortar"));
        Add("quest-violin", Quest("Practice the Violin", "Practise violin for ten minutes", child,
            SkillLineCatalogue.Scholar, QuestCadence.EveryDay(), 50, 25, 1, null, "violin"));
        Add("quest-tidy-room", Quest("Tidy Your Room", "Toys in the box, clothes in the basket, books on the shelf", child,
            SkillLineCatalogue.Housekeeping, QuestCadence.EveryDay(), 40, 25, 1, null, "bedroom"));
        Add("quest-pack-schoolbag", Quest("Pack the Schoolbag", "Homework folder, reading book, hat and water bottle in the bag", child,
            SkillLineCatalogue.Provisioning,
            QuestCadence.OnDays(DayOfWeek.Sunday, DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday),
            40, 25, 1, null, "backpack", new TimeOnly(19, 30)));
        Add("quest-ready-for-school", Quest("Ready for School on Time", "Dressed, breakfast eaten, teeth brushed, shoes on by 08:30", child,
            SkillLineCatalogue.Scholar,
            QuestCadence.OnDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
            40, 25, 1, null, "bell", new TimeOnly(8, 30)));
        Add("quest-feed-and-change", Quest("Tending the Youngest", "Feed Tam and change his nappy", infant,
            SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 40, 25, 1, SkillLineCatalogue.Apothecary, "cradle"));
        Add("quest-medication-father", Quest("The Evening Draught", "Give Aldric his evening tablets with a glass of water", elder,
            SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 30, 25, 1, null, "potion", new TimeOnly(20, 0)));

        // Pick-up quests: anyone may take them. See GAME_DESIGN.md 6.9.
        Add("quest-taxes", Quest("Slay the Tax Dragon", "Gather income statements and receipts, lodge the yearly tax return", null,
            SkillLineCatalogue.Ledger, QuestCadence.Once(), 300, 200, 6, null, "dragon"));
        Add("quest-birthday-present", Quest("The Birthday Offering", "Choose, buy and wrap the birthday present", null,
            SkillLineCatalogue.Provisioning, QuestCadence.Once(), 150, 100, 3, null, "gift"));
        Add("quest-clean-oven", Quest("Purge the Blackened Depths", "Remove racks, apply oven cleaner, wait, scrub and wipe clean", null,
            SkillLineCatalogue.Housekeeping, QuestCadence.Once(), 200, 150, 4, null, "flame"));
        Add("quest-outgrown-clothes", Quest("The Outgrown Hoard", "Sort outgrown clothes into keep, donate and bin bags", null,
            SkillLineCatalogue.Housekeeping, QuestCadence.Once(), 150, 100, 3, null, "chest"));
    }

    private static QuestDefinition Quest(
        string name,
        string taskGoal,
        CharacterId? assignedTo,
        SkillLineId skillLine,
        QuestCadence cadence,
        int experience,
        int reputation,
        int tokens,
        SkillLineId? careCreditTo,
        string iconKey,
        TimeOnly? bonusUntil = null) =>
        new(QuestDefinitionId.New(), name, taskGoal, assignedTo, skillLine, cadence, experience, reputation, tokens, careCreditTo, iconKey, bonusUntil);
}
