using System.Collections.Immutable;
using Modron.Domain.Identity;

namespace Modron.Domain.Skills;

/// <summary>A named track of related work. See docs/GAME_DESIGN.md section 4.</summary>
public sealed record SkillLine(SkillLineId Id, string Name, string Covers);

/// <summary>The skill lines a new party starts with. Seed data, editable at run time.</summary>
public static class SkillLineCatalogue
{
    public static readonly SkillLineId Cooking = new("cooking");
    public static readonly SkillLineId Provisioning = new("provisioning");
    public static readonly SkillLineId Housekeeping = new("housekeeping");
    public static readonly SkillLineId Scholar = new("scholar");
    public static readonly SkillLineId Ledger = new("ledger");
    public static readonly SkillLineId Wellbeing = new("wellbeing");

    public static ImmutableArray<SkillLine> Seed { get; } =
    [
        new(Cooking, "Cooking", "Preparing meals"),
        new(Provisioning, "Provisioning", "Shopping, stock and lunchboxes"),
        new(Housekeeping, "Housekeeping", "Dishes, laundry and tidying"),
        new(Scholar, "Scholar", "Homework, reading and music practice"),
        new(Ledger, "Ledger", "Bills, email and paperwork"),
        new(Wellbeing, "Wellbeing", "Health, hygiene and self-care, for yourself and for others")
    ];

    public static ImmutableArray<SkillLineId> SeedIds { get; } = [.. Seed.Select(line => line.Id)];
}
