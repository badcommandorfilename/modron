using Modron.Domain.Identity;
using Modron.Domain.Progression;
using Modron.Domain.Skills;

namespace Modron.Domain.Quests;

/// <summary>A template of work written by the leader. See docs/GAME_DESIGN.md section 6.2.</summary>
public record QuestDefinition(
    QuestDefinitionId Id,
    string Name,
    string FirstStep,
    CharacterId AssignedTo,
    SkillLineId SkillLine,
    QuestCadence Cadence,
    int ExperienceReward,
    int ReputationReward,
    int TokenReward,
    SkillLineId? CareCreditTo,
    string? IconKey);