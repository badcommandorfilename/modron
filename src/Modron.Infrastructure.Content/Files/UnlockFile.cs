namespace Modron.Infrastructure.Content.Files;

// These types mirror the YAML shape exactly. They are the parse boundary and are
// converted into domain records by the loader, which validates every field.

internal sealed class UnlockFile
{
    public string? SkillLine { get; set; }

    public List<UnlockEntry>? Unlocks { get; set; }
}

internal sealed class UnlockEntry
{
    public string? Id { get; set; }

    public string? Name { get; set; }

    public string? Kind { get; set; }

    public string? Standing { get; set; }

    public int? Cost { get; set; }

    public string? Description { get; set; }

    public List<string>? Requires { get; set; }

    public string? Effect { get; set; }
}
