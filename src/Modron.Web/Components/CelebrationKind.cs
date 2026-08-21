namespace Modron.Web.Components;

/// <summary>
/// What is being celebrated. Each kind carries its own colour, so the burst
/// tells you what happened before you read a word of it.
/// </summary>
public enum CelebrationKind
{
    /// <summary>An ordinary completion. Blue, the calm one.</summary>
    Quest,

    /// <summary>Something bought from a guild stall. Green.</summary>
    Purchase,

    /// <summary>A reputation standing rose. Teal.</summary>
    Standing,

    /// <summary>A long goal met. Gold.</summary>
    Achievement,

    /// <summary>A level gained, character or skill. Purple, as the experience bars are.</summary>
    Level
}

public static class CelebrationKindStyles
{
    /// <summary>The modifier class that sets the burst colour in app.css.</summary>
    public static string CssClass(this CelebrationKind kind) => kind switch
    {
        CelebrationKind.Purchase => "celebrate-purchase",
        CelebrationKind.Standing => "celebrate-standing",
        CelebrationKind.Achievement => "celebrate-achievement",
        CelebrationKind.Level => "celebrate-level",
        _ => "celebrate-quest"
    };

    /// <summary>A level, a goal or a standing earns the larger burst.</summary>
    public static bool IsMajor(this CelebrationKind kind) =>
        kind is CelebrationKind.Standing or CelebrationKind.Achievement or CelebrationKind.Level;
}
