using System.Collections.Immutable;
using FluentAssertions;
using Modron.Domain.Characters;
using Modron.Domain.Quests;
using Modron.Domain.Skills;
using Modron.Web.Services;

namespace Modron.Web.Tests;

// Loads the real files in content/. A broken template reference or a seed
// achievement pointing at a quest that no longer exists fails here, not in the browser.
public sealed class SeedContentTests
{
    private static readonly string ContentRoot = FindContentRoot();

    private static readonly ImmutableArray<QuestTemplate> Templates =
        ContentYaml.ParseTemplates(Read("quest-templates.yaml"));

    private static readonly ImmutableArray<SeedQuest> Seeds =
        ContentYaml.ParseSeedQuests(Read(Path.Combine("quests", "seed-quests.yaml")));

    private static PartyState NewParty() => new(
        ContentYaml.ParseAchievements(Read("achievements.yaml")),
        ContentYaml.ParseLoot(Read("loot.yaml")),
        Templates,
        Seeds);

    [Fact]
    public void GivenTheSeedFile_WhenItIsLoaded_ThenEveryQuestNamesAKnownTemplate()
    {
        var templateIds = Templates.Select(template => template.Id).ToHashSet();

        Seeds.Should().NotBeEmpty();
        Seeds.Should().AllSatisfy(seed =>
            templateIds.Should().Contain(seed.Template, $"seed quest '{seed.Id}' references it"));
    }

    [Fact]
    public void GivenTheSeedFile_WhenThePartyIsBuilt_ThenEveryQuestReachesABoard()
    {
        var party = NewParty();

        party.Quests.Should().HaveCount(Seeds.Length);
        party.Quests.Should().AllSatisfy(quest =>
        {
            quest.Name.Should().NotBeNullOrWhiteSpace();
            quest.TaskGoal.Should().NotBeNullOrWhiteSpace();
            quest.ExperienceReward.Should().BeGreaterThan(0);
        });
    }

    [Fact]
    public void GivenASeedQuestWithOverrides_WhenThePartyIsBuilt_ThenTheOverridesBeatTheTemplate()
    {
        var party = NewParty();

        var supper = party.Quests.Single(quest => party.QuestKeyOf(quest.Id) == "quest-evening-meal");

        // The template is a standard tier; this household pays more and adds a bonus window.
        supper.ExperienceReward.Should().Be(60);
        supper.TokenReward.Should().Be(2);
        supper.BonusUntil.Should().Be(new TimeOnly(19, 30));
        supper.AssignedTo.Should().Be(party.Leader.Id);
    }

    [Fact]
    public void GivenASeedQuestWithoutOverrides_WhenThePartyIsBuilt_ThenTheTierSetsTheRewards()
    {
        var party = NewParty();

        var lunchboxes = party.Quests.Single(quest => party.QuestKeyOf(quest.Id) == "quest-lunchboxes");

        lunchboxes.ExperienceReward.Should().Be(QuestTier.Standard.Experience);
        lunchboxes.ReputationReward.Should().Be(QuestTier.Standard.Reputation);
        lunchboxes.TokenReward.Should().Be(QuestTier.Standard.Tokens);
    }

    [Fact]
    public void GivenASeedQuestAssignedToAnyone_WhenThePartyIsBuilt_ThenItIsAPickup()
    {
        var party = NewParty();

        var taxes = party.Quests.Single(quest => party.QuestKeyOf(quest.Id) == "quest-taxes");

        taxes.IsPickup.Should().BeTrue();
        taxes.Cadence.Kind.Should().Be(CadenceKind.Once);
        party.PickupBoard().Should().Contain(entry => entry.Quest.Id == taxes.Id);
    }

    [Fact]
    public void GivenTheAchievementFile_WhenAQuestKeyIsNamed_ThenASeedQuestCarriesThatKey()
    {
        var seedIds = Seeds.Select(seed => seed.Id).ToHashSet();

        var questKeys = ContentYaml.ParseAchievements(Read("achievements.yaml"))
            .Select(achievement => achievement.QuestKey)
            .OfType<string>()
            .Distinct();

        questKeys.Should().AllSatisfy(key => seedIds.Should().Contain(key));
    }

    [Fact]
    public void GivenAQuestIsDelegated_WhenTheGiverHandsItOn_ThenTheDelegationAchievementIsAwarded()
    {
        var party = NewParty();
        var leader = party.Leader;
        var child = party.Characters.First(character => character.LifeStage == LifeStage.Child);

        var quest = party.BoardFor(leader.Id).First(entry => !entry.CompletedThisPeriod).Quest;
        party.Delegate(quest.Id, child.Id);

        // Counted on the giver, for the child's stage and for anyone at once. See GD-38.
        party.DelegationCount(leader.Id, LifeStage.Child).Should().Be(1);
        party.DelegationCount(leader.Id).Should().Be(1);
        party.DelegationCount(child.Id).Should().Be(0);

        party.IsAwarded(leader.Id, "ach-delegate-child-1").Should().BeTrue();
        party.IsAwarded(leader.Id, "ach-delegate-any-1").Should().BeTrue();
        party.IsAwarded(leader.Id, "ach-delegate-elder-1").Should().BeFalse();
        party.IsAwarded(leader.Id, "ach-delegate-child-2").Should().BeFalse();
    }

    [Fact]
    public void GivenADelegationAchievement_WhenItIsAwarded_ThenItsTokensLandInTheNamedGuild()
    {
        var party = NewParty();
        var leader = party.Leader;
        var elder = party.Characters.First(character => character.LifeStage == LifeStage.Elder);

        var before = party.Leader.TokenBalance(SkillLineCatalogue.Wellbeing);
        var quest = party.BoardFor(leader.Id).First(entry => !entry.CompletedThisPeriod).Quest;
        party.Delegate(quest.Id, elder.Id);

        // The trigger names no guild, so the reward's own guild decides where the tokens go.
        party.IsAwarded(leader.Id, "ach-delegate-elder-1").Should().BeTrue();
        party.Leader.TokenBalance(SkillLineCatalogue.Wellbeing).Should().BeGreaterThan(before);
    }

    private static string Read(string relativePath) =>
        File.ReadAllText(Path.Combine(ContentRoot, relativePath));

    private static string FindContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("The content directory was not found above the test output.");
    }
}
