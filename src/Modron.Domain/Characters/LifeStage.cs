namespace Modron.Domain.Characters;

/// <summary>What the application allows a character to do. Separate from the class.</summary>
public enum LifeStage
{
    Adult,
    Elder,
    Child,
    Infant
}

public enum PartyRole
{
    Leader,
    Member
}

public static class LifeStageRules
{
    /// <summary>An infant cannot complete work. Another character acts for it.</summary>
    public static bool CanAct(this LifeStage stage) => stage != LifeStage.Infant;

    public static bool CanLinkAccount(this LifeStage stage) => stage != LifeStage.Infant;

    public static bool UsesSimpleBoard(this LifeStage stage) => stage == LifeStage.Child;
}
