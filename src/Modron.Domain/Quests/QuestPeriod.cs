namespace Modron.Domain.Quests;

/// <summary>Identifies one occurrence window of a quest. Stable and storable.</summary>
public readonly record struct QuestPeriod(string Value)
{
    public override string ToString() => Value;
}
