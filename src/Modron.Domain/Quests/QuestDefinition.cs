using Modron.Domain.Identity;
using Modron.Domain.Progression;
using Modron.Domain.Skills;

namespace Modron.Domain.Quests;

/// <summary>A template of work written by any member. See docs/GAME_DESIGN.md section 6.2.
/// An empty AssignedTo makes it a pick-up quest for the whole party.</summary>
public record QuestDefinition(
    QuestDefinitionId Id,
    string Name,
    string TaskGoal,
    CharacterId? AssignedTo,
    SkillLineId SkillLine,
    QuestCadence Cadence,
    int ExperienceReward,
    int ReputationReward,
    int TokenReward,
    SkillLineId? CareCreditTo,
    string? IconKey,
    TimeOnly? BonusUntil = null,
    bool IsRetired = false)
{
    public bool IsPickup => AssignedTo is null;
}