using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Progression;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;

namespace Modron.Domain.Characters;

/// <summary>A person in the party. Immutable; every rule returns a new instance.</summary>
public sealed record Character
{
    private Character(
        CharacterId id,
        string name,
        CharacterClassId characterClass,
        LifeStage lifeStage,
        PartyRole role,
        LevelProgress progress,
        ImmutableDictionary<SkillLineId, LevelProgress> skills,
        ImmutableDictionary<SkillLineId, ReputationProgress> reputation,
        TokenWallet tokens,
        OwnedUnlocks unlocks,
        ImmutableArray<string> titles,
        ImmutableDictionary<CharacterClassId, int> classLevels,
        AccountId? linkedAccount)
    {
        Id = id;
        Name = name;
        Class = characterClass;
        LifeStage = lifeStage;
        Role = role;
        Progress = progress;
        Skills = skills;
        Reputation = reputation;
        Tokens = tokens;
        Unlocks = unlocks;
        Titles = titles;
        ClassLevels = classLevels;
        LinkedAccount = linkedAccount;
    }

    public CharacterId Id { get; init; }

    public string Name { get; init; }

    public CharacterClassId Class { get; init; }

    public LifeStage LifeStage { get; init; }

    public PartyRole Role { get; init; }

    public LevelProgress Progress { get; init; }

    public ImmutableDictionary<SkillLineId, LevelProgress> Skills { get; init; }

    public ImmutableDictionary<SkillLineId, ReputationProgress> Reputation { get; init; }

    public TokenWallet Tokens { get; init; }

    public OwnedUnlocks Unlocks { get; init; }

    public ImmutableArray<string> Titles { get; init; }

    /// <summary>Levels held in each class. See GAME_DESIGN.md section 3.6.</summary>
    public ImmutableDictionary<CharacterClassId, int> ClassLevels { get; init; }

    public AccountId? LinkedAccount { get; init; }

    public int Level => Progress.Level;

    public int Experience => Progress.Experience;

    public bool CanAct => LifeStage.CanAct();

    public bool UsesSimpleBoard => LifeStage.UsesSimpleBoard();

    public static Character Create(
        string name,
        CharacterClassId characterClass,
        LifeStage lifeStage,
        PartyRole role,
        IReadOnlyCollection<SkillLineId> skillLines)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(skillLines);

        if (skillLines.Count == 0)
        {
            throw new ArgumentException("A character needs at least one skill line.", nameof(skillLines));
        }

        var skills = skillLines.ToImmutableDictionary(line => line, _ => LevelProgress.AtStart);
        var reputation = skillLines.ToImmutableDictionary(line => line, _ => ReputationProgress.AtStart);

        return new Character(
            CharacterId.New(),
            name.Trim(),
            characterClass,
            lifeStage,
            role,
            LevelProgress.AtStart,
            skills,
            reputation,
            TokenWallet.Empty,
            OwnedUnlocks.None,
            [],
            ImmutableDictionary<CharacterClassId, int>.Empty.Add(characterClass, 1),
            null);
    }

    public int SkillLevel(SkillLineId line) => RequireSkill(line).Level;

    public int SkillExperience(SkillLineId line) => RequireSkill(line).Experience;

    public CharacterAwardResult AwardSkillExperience(SkillLineId line, int experience)
    {
        var skillResult = SkillCurve.Award(RequireSkill(line), experience);
        var characterResult = CharacterCurve.Award(Progress, experience);

        var updated = this with
        {
            Skills = Skills.SetItem(line, skillResult.Progress),
            Progress = characterResult.Progress
        };

        return new CharacterAwardResult(updated, skillResult.LevelsGained, characterResult.LevelsGained);
    }

    public int ReputationPoints(SkillLineId line) => RequireTrack(line).Points;

    public Standing StandingOn(SkillLineId line, ReputationLadder? ladder = null) =>
        (ladder ?? ReputationLadder.Default).StandingFor(RequireTrack(line).Points);

    public CharacterReputationResult AwardReputation(
        SkillLineId line,
        int points,
        ReputationLadder? ladder = null)
    {
        var result = (ladder ?? ReputationLadder.Default).Award(RequireTrack(line), points);

        return new CharacterReputationResult(
            this with { Reputation = Reputation.SetItem(line, result.Progress) },
            result.StandingsGained);
    }

    public int TokenBalance(SkillLineId line) => Tokens.Balance(line);

    public Character GrantTokens(SkillLineId line, int amount) =>
        this with { Tokens = Tokens.Grant(line, amount) };

    public bool Owns(UnlockId unlock) => Unlocks.Contains(unlock);

    public Character BuyUnlock(UnlockDefinition definition, ReputationLadder? ladder = null)
    {
        ArgumentNullException.ThrowIfNull(definition);

        var result = UnlockPurchase.Buy(
            definition,
            Tokens,
            RequireTrack(definition.SkillLine),
            Unlocks,
            ladder);

        return this with { Tokens = result.Wallet, Unlocks = result.Owned };
    }

    public Character AddSkillLine(SkillLineId line) =>
        Skills.ContainsKey(line)
            ? this
            : this with
            {
                Skills = Skills.Add(line, LevelProgress.AtStart),
                Reputation = Reputation.Add(line, ReputationProgress.AtStart)
            };

    public Character AwardTitle(string title)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(title);

        return Titles.Contains(title) ? this : this with { Titles = Titles.Add(title) };
    }

    public Character LinkAccount(AccountId account)
    {
        if (!LifeStage.CanLinkAccount())
        {
            throw new InvalidOperationException(
                $"A character with the {LifeStage} life stage cannot hold an account.");
        }

        return this with { LinkedAccount = account };
    }

    /// <summary>Changing the class keeps every earned value. See GD-18.</summary>
    public Character ChangeClass(CharacterClassId characterClass) =>
        this with { Class = characterClass };

    public int ClassLevel(CharacterClassId characterClass) =>
        ClassLevels.GetValueOrDefault(characterClass, 0);

    /// <summary>Class points earned by levelling and not yet spent. See GD-34.</summary>
    public int UnspentClassPoints => Level - ClassLevels.Values.Sum();

    /// <summary>Spends one class point on a class. Permanent. See GAME_DESIGN.md 3.6.</summary>
    public Character SpendClassPoint(CharacterClassId characterClass)
    {
        if (UnspentClassPoints <= 0)
        {
            throw new InvalidOperationException($"'{Name}' has no class point to spend.");
        }

        return this with
        {
            ClassLevels = ClassLevels.SetItem(characterClass, ClassLevel(characterClass) + 1)
        };
    }

    /// <summary>Changing the life stage keeps every earned value. See GD-18.</summary>
    public Character ChangeLifeStage(LifeStage lifeStage) =>
        this with { LifeStage = lifeStage };

    private LevelProgress RequireSkill(SkillLineId line) =>
        Skills.TryGetValue(line, out var progress)
            ? progress
            : throw new InvalidOperationException($"Character '{Name}' has no skill line '{line}'.");

    private ReputationProgress RequireTrack(SkillLineId line) =>
        Reputation.TryGetValue(line, out var progress)
            ? progress
            : throw new InvalidOperationException($"Character '{Name}' has no reputation track '{line}'.");
}
