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

/// <summary>Everything a completion granted, for the reward panel. See GAME_DESIGN.md 6.5.</summary>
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
    string? CareCreditSkillName);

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

/// <summary>
/// The in-memory party, seeded with the household from docs/CUSTOMER.md.
/// Holds the state that the API and Firestore will hold later.
/// </summary>
public sealed class PartyState
{
    private readonly List<Character> characters = [];
    private readonly List<QuestDefinition> quests = [];
    private readonly Dictionary<QuestDefinitionId, QuestStreak> streaks = [];

    public PartyState()
    {
        var bren = Character.Create("Bren", CharacterClassCatalogue.Shepherd, LifeStage.Adult, PartyRole.Leader, SkillLineCatalogue.SeedIds);
        var daughter = Character.Create("Wren", CharacterClassCatalogue.Seer, LifeStage.Child, PartyRole.Member, SkillLineCatalogue.SeedIds);
        var son = Character.Create("Tam", CharacterClassCatalogue.Paragon, LifeStage.Infant, PartyRole.Member, SkillLineCatalogue.SeedIds);
        var father = Character.Create("Aldric", CharacterClassCatalogue.Sentinel, LifeStage.Elder, PartyRole.Member, SkillLineCatalogue.SeedIds);

        characters.AddRange([bren, daughter, son, father]);
        LeaderId = bren.Id;

        SeedQuests(bren.Id, daughter.Id, son.Id, father.Id);
    }

    public event Action? Changed;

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

    /// <summary>The board for a day. Observing applies the miss rule; see CUS-08.</summary>
    public IReadOnlyList<BoardEntry> BoardFor(CharacterId id)
    {
        var day = Today;

        return quests
            .Where(quest => quest.AssignedTo == id && quest.Cadence.IsActiveOn(day))
            .Select(quest =>
            {
                var observed = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);
                streaks[quest.Id] = observed;

                return new BoardEntry(quest, observed, observed.IsCompletedFor(quest.Cadence.PeriodFor(day)));
            })
            .ToList();
    }

    public int OpenQuestCount(CharacterId id) =>
        BoardFor(id).Count(entry => !entry.CompletedThisPeriod);

    /// <summary>Completion, per GAME_DESIGN.md 6.5. The actor is the leader when the subject cannot act.</summary>
    public CompletionResult Complete(QuestDefinitionId questId)
    {
        var quest = quests.First(definition => definition.Id == questId);
        var subject = CharacterById(quest.AssignedTo);
        var actor = subject.CanAct ? subject : Leader;
        var day = Today;
        var period = quest.Cadence.PeriodFor(day);
        var streak = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);

        if (streak.IsCompletedFor(period))
        {
            throw new InvalidOperationException($"'{quest.Name}' is already complete for this period.");
        }

        var affordableBefore = AffordableUnlocks(subject);

        var advanced = streak.Advance(quest.Cadence, day);
        streaks[quest.Id] = advanced;

        var favouredBonus = ClassFavours(subject.Class, quest.SkillLine) ? 1 : 0;

        var awarded = subject.AwardSkillExperience(quest.SkillLine, quest.ExperienceReward);
        var reputed = awarded.Character.AwardReputation(quest.SkillLine, quest.ReputationReward + favouredBonus);
        var tokens = quest.TokenReward + advanced.TokenBonus;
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
            careCreditSkillName);
    }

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
        Changed?.Invoke();

        return definition;
    }

    /// <summary>Due and late quests for the whole party. See CUS-15.</summary>
    public IReadOnlyList<ReminderEntry> Reminders()
    {
        var day = Today;
        var entries = new List<ReminderEntry>();

        foreach (var quest in quests)
        {
            if (!quest.Cadence.IsActiveOn(day))
            {
                continue;
            }

            var observed = StreakOf(quest.Id).AsObservedOn(quest.Cadence, day);

            if (observed.IsCompletedFor(quest.Cadence.PeriodFor(day)))
            {
                continue;
            }

            var name = CharacterById(quest.AssignedTo).Name;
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

    private QuestStreak StreakOf(QuestDefinitionId id) =>
        streaks.TryGetValue(id, out var streak) ? streak : QuestStreak.None;

    private void Replace(Character updated)
    {
        var index = characters.FindIndex(character => character.Id == updated.Id);
        characters[index] = updated;
    }

    private void SeedQuests(CharacterId leader, CharacterId child, CharacterId infant, CharacterId elder)
    {
        // Mirrored from content/quests/seed-quests.yaml.
        quests.AddRange(
        [
            Quest("Marching Rations", "Open the fridge and put four things on the bench", leader,
                SkillLineCatalogue.Provisioning, QuestCadence.OnDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
                50, 25, 1, null, "lunchbox"),
            Quest("Supper for the Company", "Choose the meal and take the meat out", leader,
                SkillLineCatalogue.Cooking, QuestCadence.EveryDay(), 60, 25, 2, null, "cooking-pot"),
            Quest("Scouring the Cauldrons", "Fill the sink with hot water", leader,
                SkillLineCatalogue.Housekeeping, QuestCadence.EveryDay(), 40, 25, 1, null, "dishes"),
            Quest("The Daily Draught", "Look at the pill box", leader,
                SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 30, 25, 1, null, "potion"),
            Quest("The Apprentice's Lesson", "Sit down at the table with her and open the book", leader,
                SkillLineCatalogue.Scholar, QuestCadence.OnDays(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday),
                50, 25, 1, SkillLineCatalogue.Scholar, "book"),
            Quest("Provisioning the Expedition", "Look at the standing list", leader,
                SkillLineCatalogue.Provisioning, QuestCadence.EveryWeek(DayOfWeek.Saturday), 120, 90, 3, null, "basket"),
            Quest("Supplies for the Youngest", "Count what is left", leader,
                SkillLineCatalogue.Provisioning, QuestCadence.EveryWeek(DayOfWeek.Saturday), 80, 60, 2, null, "bottle"),
            Quest("The Unopened Correspondence", "Open the inbox and read one message", leader,
                SkillLineCatalogue.Ledger, QuestCadence.EveryWeek(DayOfWeek.Monday), 100, 90, 3, null, "scroll"),
            Quest("Settling the Accounts", "Open the folder", leader,
                SkillLineCatalogue.Ledger, QuestCadence.EveryMonth(1), 200, 180, 5, null, "coins"),
            Quest("Restocking the Apothecary", "Check how many days remain", leader,
                SkillLineCatalogue.Apothecary, QuestCadence.EveryMonth(1), 150, 150, 4, null, "mortar"),
            Quest("Practice the Violin", "Take the violin out of the case", child,
                SkillLineCatalogue.Scholar, QuestCadence.EveryDay(), 50, 25, 1, null, "violin"),
            Quest("Tidy Your Room", "Put five things away", child,
                SkillLineCatalogue.Housekeeping, QuestCadence.EveryDay(), 40, 25, 1, null, "bedroom"),
            Quest("Tending the Youngest", "Take him to the changing station", infant,
                SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 40, 25, 1, SkillLineCatalogue.Apothecary, "cradle"),
            Quest("The Evening Draught", "Look at the pill box", elder,
                SkillLineCatalogue.Apothecary, QuestCadence.EveryDay(), 30, 25, 1, null, "potion")
        ]);
    }

    private static QuestDefinition Quest(
        string name,
        string firstStep,
        CharacterId assignedTo,
        SkillLineId skillLine,
        QuestCadence cadence,
        int experience,
        int reputation,
        int tokens,
        SkillLineId? careCreditTo,
        string iconKey) =>
        new(QuestDefinitionId.New(), name, firstStep, assignedTo, skillLine, cadence, experience, reputation, tokens, careCreditTo, iconKey);
}
