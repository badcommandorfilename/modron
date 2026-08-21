namespace Modron.Domain.Identity;

public readonly record struct CharacterId(Guid Value)
{
    public static CharacterId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct SkillLineId(string Value)
{
    public override string ToString() => Value;
}

public readonly record struct QuestDefinitionId(Guid Value)
{
    public static QuestDefinitionId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct AchievementId(Guid Value)
{
    public static AchievementId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

public readonly record struct RewardOfferId(Guid Value)
{
    public static RewardOfferId New() => new(Guid.CreateVersion7());

    public override string ToString() => Value.ToString();
}

/// <summary>The subject claim of the external identity provider.</summary>
public readonly record struct AccountId(string Value)
{
    public override string ToString() => Value;
}
