using System.Collections.Immutable;
using Modron.Domain.Skills;

namespace Modron.Domain.Characters;

/// <summary>The classes a new party starts with. Seed data, editable at run time.</summary>
public static class CharacterClassCatalogue
{
    public static readonly CharacterClassId Sentinel = new("sentinel");
    public static readonly CharacterClassId Paragon = new("paragon");
    public static readonly CharacterClassId Shepherd = new("shepherd");
    public static readonly CharacterClassId Catalyst = new("catalyst");
    public static readonly CharacterClassId Warden = new("warden");
    public static readonly CharacterClassId Scholar = new("scholar");
    public static readonly CharacterClassId Artisan = new("artisan");
    public static readonly CharacterClassId Seer = new("seer");
    public static readonly CharacterClassId Pathfinder = new("pathfinder");
    public static readonly CharacterClassId Phantom = new("phantom");
    public static readonly CharacterClassId Herald = new("herald");
    public static readonly CharacterClassId Strategist = new("strategist");

    public static ImmutableArray<CharacterClassArchetype> Seed { get; } =
    [
        new(
            Sentinel,
            "The Sentinel",
            "The unshakable wall",
            "Holds the frontline and keeps watch. Makes sure that others can work without fear of ambush or hazard.",
            [SkillLineCatalogue.Housekeeping, SkillLineCatalogue.Apothecary]),
        new(
            Paragon,
            "The Paragon",
            "The inspiring ideal",
            "Leads by example, draws the pressure, and holds the values of the group steady.",
            [SkillLineCatalogue.Housekeeping, SkillLineCatalogue.Scholar]),
        new(
            Shepherd,
            "The Shepherd",
            "The keeper of the flock",
            "Guards the health and the spirit of the party through hard journeys. Nobody is left behind.",
            [SkillLineCatalogue.Apothecary, SkillLineCatalogue.Cooking]),
        new(
            Catalyst,
            "The Catalyst",
            "The force multiplier",
            "Sets up advantage, makes openings, and raises what the others already do well.",
            [SkillLineCatalogue.Provisioning, SkillLineCatalogue.Ledger]),
        new(
            Warden,
            "The Warden",
            "The sanctuary builder",
            "Secures safe places to rest and recover, and holds the ground around them.",
            [SkillLineCatalogue.Housekeeping, SkillLineCatalogue.Provisioning]),
        new(
            Scholar,
            "The Scholar",
            "The seeker of truth",
            "Reads what others cannot, finds the weakness, and turns knowledge into an advantage.",
            [SkillLineCatalogue.Scholar, SkillLineCatalogue.Ledger]),
        new(
            Artisan,
            "The Artisan",
            "The master creator",
            "Keeps the gear working, builds what is missing, and gets past the physical barrier.",
            [SkillLineCatalogue.Cooking, SkillLineCatalogue.Housekeeping]),
        new(
            Seer,
            "The Seer",
            "The reader of fate",
            "Sees the unseen, spots the illusion, and senses the danger before it lands.",
            [SkillLineCatalogue.Scholar, SkillLineCatalogue.Apothecary]),
        new(
            Pathfinder,
            "The Pathfinder",
            "The waymaker",
            "Guides the group through wild country or crowded streets, forages, and opens the escape route.",
            [SkillLineCatalogue.Provisioning, SkillLineCatalogue.Cooking]),
        new(
            Phantom,
            "The Phantom",
            "The unseen hand",
            "Does the high stakes work without drawing attention, and gathers what others cannot reach.",
            [SkillLineCatalogue.Housekeeping, SkillLineCatalogue.Ledger]),
        new(
            Herald,
            "The Herald",
            "The envoy and orator",
            "Commands the social encounter, brokers the alliance, and turns a hostile room.",
            [SkillLineCatalogue.Ledger, SkillLineCatalogue.Scholar]),
        new(
            Strategist,
            "The Strategist",
            "The mastermind",
            "Plans the approach, the logistics and the fallback before the party moves.",
            [SkillLineCatalogue.Ledger, SkillLineCatalogue.Provisioning])
    ];

    public static CharacterClassArchetype Require(CharacterClassId id) =>
        Seed.FirstOrDefault(archetype => archetype.Id == id)
        ?? throw new InvalidOperationException($"There is no character class '{id}'.");
}
