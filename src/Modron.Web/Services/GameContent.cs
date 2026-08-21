using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Modron.Domain.Skills;

namespace Modron.Web.Services;

/// <summary>One reputation track and its token, from content/reputation-tracks.yaml.</summary>
public sealed record TrackInfo(
    SkillLineId SkillLine,
    string TrackName,
    string TokenName,
    string TokenPlural,
    string Icon);

/// <summary>
/// The seed content of a new party, mirrored from the files under content/.
/// This moves to the API once the content endpoints exist.
/// </summary>
public static class GameContent
{
    private static readonly SkillLineId Cooking = SkillLineCatalogue.Cooking;
    private static readonly SkillLineId Provisioning = SkillLineCatalogue.Provisioning;
    private static readonly SkillLineId Housekeeping = SkillLineCatalogue.Housekeeping;
    private static readonly SkillLineId Scholar = SkillLineCatalogue.Scholar;
    private static readonly SkillLineId Ledger = SkillLineCatalogue.Ledger;
    private static readonly SkillLineId Apothecary = SkillLineCatalogue.Apothecary;

    public static ImmutableArray<TrackInfo> Tracks { get; } =
    [
        new(Cooking, "The Kitchen", "Chef's Mark", "Chef's Marks", "🍳"),
        new(Provisioning, "The Larder", "Forager's Mark", "Forager's Marks", "🧺"),
        new(Housekeeping, "The Household", "Warden's Mark", "Warden's Marks", "🧹"),
        new(Scholar, "The Study", "Scholar's Mark", "Scholar's Marks", "📖"),
        new(Ledger, "The Counting House", "Steward's Mark", "Steward's Marks", "🪙"),
        new(Apothecary, "The Infirmary", "Healer's Mark", "Healer's Marks", "🧪")
    ];

    public static TrackInfo TrackFor(SkillLineId line) =>
        Tracks.First(track => track.SkillLine == line);

    public static string SkillLineName(SkillLineId line) =>
        SkillLineCatalogue.Seed.First(skill => skill.Id == line).Name;

    public static ImmutableArray<UnlockDefinition> Unlocks { get; } =
    [
        // Cooking, from content/unlocks/cooking.yaml.
        Unlock("cooking-recipe-scrambled-eggs", "Recipe: Scrambled Eggs", UnlockKind.Recipe, Cooking, Standing.Neutral, 3,
            "Low heat, constant stirring, off the heat before it looks done."),
        Unlock("cooking-recipe-tomato-pasta", "Recipe: Simple Tomato Pasta", UnlockKind.Recipe, Cooking, Standing.Neutral, 3,
            "Garlic, tinned tomatoes, salt, time. The base of a hundred meals."),
        Unlock("cooking-sharpened-knife", "A Sharpened Knife", UnlockKind.Component, Cooking, Standing.Neutral, 4,
            "Required by the recipes that ask for real knife work."),
        Unlock("cooking-recipe-roast-chicken", "Recipe: Roast Chicken and Vegetables", UnlockKind.Recipe, Cooking, Standing.Friendly, 3,
            "One tray, one hour, leftovers for tomorrow.", "cooking-recipe-scrambled-eggs"),
        Unlock("cooking-recipe-fresh-bread", "Recipe: Fresh Bread", UnlockKind.Recipe, Cooking, Standing.Friendly, 3,
            "Flour, water, salt, yeast. The house smells like an achievement."),
        Unlock("cooking-rare-spices", "Rare Spices", UnlockKind.Component, Cooking, Standing.Friendly, 5,
            "Required by the tier 4 recipes."),
        Unlock("cooking-recipe-slow-roast-lamb", "Recipe: Slow Roast Lamb", UnlockKind.Recipe, Cooking, Standing.Honored, 5,
            "Four hours at a low temperature. Almost no work, enormous result.", "cooking-recipe-roast-chicken"),
        Unlock("cooking-recipe-risotto", "Recipe: Risotto from Scratch", UnlockKind.Recipe, Cooking, Standing.Honored, 5,
            "Twenty minutes of stirring. A lesson in patience that tastes good.", "cooking-sharpened-knife"),
        Unlock("cooking-takeaway-voucher", "A Takeaway Voucher", UnlockKind.Consumable, Cooking, Standing.Honored, 6,
            "A night off from cooking, earned rather than taken. The household honours it."),
        Unlock("cooking-recipe-fresh-pasta", "Recipe: Fresh Pasta by Hand", UnlockKind.Recipe, Cooking, Standing.Revered, 8,
            "Eggs and flour and hands. The dish that makes people ask how.", "cooking-recipe-risotto", "cooking-rare-spices"),
        Unlock("cooking-recipe-whole-fish", "Recipe: Whole Fish, Filleted and Pan Fried", UnlockKind.Recipe, Cooking, Standing.Revered, 8,
            "The fishing skill made real. Buy it whole, break it down, cook it well.", "cooking-sharpened-knife"),
        Unlock("cooking-steady-hands", "Steady Hands", UnlockKind.Enhancement, Cooking, Standing.Revered, 10,
            "The Kitchen grants one extra reputation for each quest."),
        Unlock("cooking-recipe-three-course", "Recipe: A Three Course Meal for Guests", UnlockKind.Recipe, Cooking, Standing.Exalted, 12,
            "Timed, plated, served. The birthday dinner, cooked by you.", "cooking-recipe-fresh-pasta", "cooking-recipe-slow-roast-lamb"),
        Unlock("cooking-chefs-hat", "The Chef's Hat", UnlockKind.Cosmetic, Cooking, Standing.Exalted, 25,
            "Worn on the character portrait. The mark of the household cook."),
        Unlock("cooking-guild-banner", "Feast Banner of the Kitchen", UnlockKind.Consumable, Cooking, Standing.Friendly, 4,
            "Raise it to rally the stove. For 24 hours, Kitchen quests grant one extra Chef's Mark and a quarter more experience."),

        // Provisioning, from content/unlocks/provisioning.yaml.
        Unlock("provisioning-weekly-list", "Method: The Standing List", UnlockKind.Recipe, Provisioning, Standing.Neutral, 3,
            "One list that lives on the fridge and is never written from scratch again."),
        Unlock("provisioning-lunchbox-rotation", "Method: A Five Day Lunchbox Rotation", UnlockKind.Recipe, Provisioning, Standing.Neutral, 3,
            "Five plans, so the morning needs no decision."),
        Unlock("provisioning-good-containers", "Good Containers", UnlockKind.Component, Provisioning, Standing.Friendly, 4,
            "Required by the batch cooking methods."),
        Unlock("provisioning-batch-cook", "Method: Batch Cook on Sunday", UnlockKind.Recipe, Provisioning, Standing.Friendly, 5,
            "Cook once, eat four times. The single best return on an hour.", "provisioning-good-containers"),
        Unlock("provisioning-deep-pantry", "Deep Pantry", UnlockKind.Enhancement, Provisioning, Standing.Honored, 8,
            "Every fifth Provisioning quest grants one extra Forager's Mark."),
        Unlock("provisioning-delivery-slot", "A Grocery Delivery", UnlockKind.Consumable, Provisioning, Standing.Honored, 5,
            "Skip the shop this week. Earned, so it does not feel like giving up."),
        Unlock("provisioning-month-of-meals", "Method: A Month of Meals, Planned", UnlockKind.Recipe, Provisioning, Standing.Revered, 8,
            "Four weeks of plans, so a bad week cannot break the food.", "provisioning-batch-cook"),
        Unlock("provisioning-full-larder", "The Full Larder", UnlockKind.Cosmetic, Provisioning, Standing.Exalted, 25,
            "A shown banner on the party page. The household never runs short."),
        Unlock("provisioning-guild-banner", "Marching Horn of the Larder", UnlockKind.Consumable, Provisioning, Standing.Friendly, 4,
            "Sound it before the big shop. For 24 hours, Larder quests grant one extra Forager's Mark and a quarter more experience."),

        // Housekeeping, from content/unlocks/housekeeping.yaml.
        Unlock("housekeeping-ten-minute-reset", "Method: The Ten Minute Reset", UnlockKind.Recipe, Housekeeping, Standing.Neutral, 3,
            "One room, ten minutes, a timer. Starting is the whole problem."),
        Unlock("housekeeping-one-touch", "Method: One Touch Handling", UnlockKind.Recipe, Housekeeping, Standing.Neutral, 3,
            "The thing goes where it lives, not on the nearest flat surface."),
        Unlock("housekeeping-right-tools", "The Right Tools", UnlockKind.Component, Housekeeping, Standing.Friendly, 4,
            "Required by the deep clean methods."),
        Unlock("housekeeping-evening-round", "Method: The Evening Round", UnlockKind.Recipe, Housekeeping, Standing.Friendly, 5,
            "Fifteen minutes before bed, so the morning starts clean."),
        Unlock("housekeeping-clean-slate", "A Clean Slate", UnlockKind.Consumable, Housekeeping, Standing.Honored, 6,
            "One missed Housekeeping day is forgiven and the streak survives."),
        Unlock("housekeeping-deep-clean", "Method: The Seasonal Deep Clean", UnlockKind.Recipe, Housekeeping, Standing.Honored, 5,
            "One room, properly, four times a year.", "housekeeping-right-tools"),
        Unlock("housekeeping-house-in-order", "House in Order", UnlockKind.Enhancement, Housekeeping, Standing.Revered, 10,
            "A missed Housekeeping period reduces the streak by half rather than to zero."),
        Unlock("housekeeping-the-sanctuary", "The Sanctuary", UnlockKind.Cosmetic, Housekeeping, Standing.Exalted, 25,
            "A shown banner on the party page. This house is a place to rest."),
        Unlock("housekeeping-guild-banner", "War Drum of the Household", UnlockKind.Consumable, Housekeeping, Standing.Friendly, 4,
            "Beat it and blitz the whole house. For 24 hours, Household quests grant one extra Warden's Mark and a quarter more experience."),

        // Scholar, from content/unlocks/scholar.yaml.
        Unlock("scholar-five-minute-start", "Method: The Five Minute Start", UnlockKind.Recipe, Scholar, Standing.Neutral, 3,
            "Sit down and do five minutes. Stopping after five is allowed."),
        Unlock("scholar-reading-together", "Method: Reading Together", UnlockKind.Recipe, Scholar, Standing.Neutral, 3,
            "One book, one chapter, every night."),
        Unlock("scholar-sticker-chart", "A Sheet of Stars", UnlockKind.Cosmetic, Scholar, Standing.Neutral, 2,
            "Stars shown on the character sheet. Small, immediate, and it works."),
        Unlock("scholar-quiet-corner", "A Quiet Corner", UnlockKind.Component, Scholar, Standing.Friendly, 4,
            "Required by the longer practice methods."),
        Unlock("scholar-scales-daily", "Method: Scales Before Songs", UnlockKind.Recipe, Scholar, Standing.Friendly, 5,
            "Ten minutes of scales, then the piece she actually wants to play.", "scholar-quiet-corner"),
        Unlock("scholar-choose-the-quest", "Choose Tomorrow's Quest", UnlockKind.Consumable, Scholar, Standing.Honored, 5,
            "The child picks one quest for the household tomorrow. Enormously motivating."),
        Unlock("scholar-quick-study", "Quick Study", UnlockKind.Enhancement, Scholar, Standing.Honored, 8,
            "The Study grants one extra reputation for each quest."),
        Unlock("scholar-performance", "Method: A Performance for the Family", UnlockKind.Recipe, Scholar, Standing.Revered, 8,
            "One piece, played to everyone, on a chosen date.", "scholar-scales-daily"),
        Unlock("scholar-the-loremaster", "The Loremaster", UnlockKind.Cosmetic, Scholar, Standing.Exalted, 25,
            "A title and a portrait border. Knowledge, earned slowly."),
        Unlock("scholar-guild-banner", "Candle of Furious Study", UnlockKind.Consumable, Scholar, Standing.Friendly, 4,
            "Light it for a study blitz. For 24 hours, Study quests grant one extra Scholar's Mark and a quarter more experience."),

        // Ledger, from content/unlocks/ledger.yaml.
        Unlock("ledger-open-the-envelope", "Method: Open the Envelope", UnlockKind.Recipe, Ledger, Standing.Neutral, 2,
            "Open it and read it. No action required today. That is the whole method."),
        Unlock("ledger-one-email", "Method: One Email, Three Lines", UnlockKind.Recipe, Ledger, Standing.Neutral, 3,
            "Three lines is a complete reply. A perfect reply that is never sent is worth nothing."),
        Unlock("ledger-a-single-folder", "A Single Folder", UnlockKind.Component, Ledger, Standing.Neutral, 4,
            "Required by the paperwork methods. Everything goes in one place."),
        Unlock("ledger-bill-calendar", "Method: The Bill Calendar", UnlockKind.Recipe, Ledger, Standing.Friendly, 5,
            "Every due date in one place, with a reminder three days early.", "ledger-a-single-folder"),
        Unlock("ledger-automatic-payments", "Method: Automate What Repeats", UnlockKind.Recipe, Ledger, Standing.Friendly, 5,
            "A bill that pays itself cannot be forgotten. Set it up once."),
        Unlock("ledger-someone-else-calls", "Delegate One Call", UnlockKind.Consumable, Ledger, Standing.Honored, 6,
            "Another adult in the household makes the difficult phone call."),
        Unlock("ledger-clear-desk", "Clear Desk", UnlockKind.Enhancement, Ledger, Standing.Honored, 8,
            "A missed Ledger period reduces the streak by half rather than to zero."),
        Unlock("ledger-annual-review", "Method: The Annual Review", UnlockKind.Recipe, Ledger, Standing.Revered, 8,
            "One hour a year on every subscription and every rate.", "ledger-bill-calendar"),
        Unlock("ledger-the-steward", "The Steward", UnlockKind.Cosmetic, Ledger, Standing.Exalted, 25,
            "A title and a portrait border. Nothing is late any more."),
        Unlock("ledger-guild-banner", "Seal of the Counting House", UnlockKind.Consumable, Ledger, Standing.Friendly, 4,
            "Break the seal and face the paperwork. For 24 hours, Counting House quests grant one extra Steward's Mark and a quarter more experience."),

        // Apothecary, from content/unlocks/apothecary.yaml.
        Unlock("apothecary-same-place", "Method: Always the Same Place", UnlockKind.Recipe, Apothecary, Standing.Neutral, 2,
            "Medication lives in one place, next to a thing you touch every morning."),
        Unlock("apothecary-a-weekly-box", "A Weekly Pill Box", UnlockKind.Component, Apothecary, Standing.Neutral, 4,
            "Required by the tracking methods. One glance shows whether today is done."),
        Unlock("apothecary-nappy-station", "A Stocked Changing Station", UnlockKind.Component, Apothecary, Standing.Neutral, 4,
            "Required by the infant care methods. Everything within one arm's reach."),
        Unlock("apothecary-sunday-refill", "Method: The Sunday Refill", UnlockKind.Recipe, Apothecary, Standing.Friendly, 5,
            "Fill the box every Sunday. One task replaces seven decisions.", "apothecary-a-weekly-box"),
        Unlock("apothecary-repeat-prescription", "Method: Order Before the Last Week", UnlockKind.Recipe, Apothecary, Standing.Friendly, 5,
            "Order the repeat when a week remains, not when the box is empty."),
        Unlock("apothecary-light-sleeper", "Light Sleeper", UnlockKind.Enhancement, Apothecary, Standing.Honored, 8,
            "The reminder panel shows Apothecary quests before all others."),
        Unlock("apothecary-an-hour-of-sleep", "An Hour of Sleep", UnlockKind.Consumable, Apothecary, Standing.Honored, 6,
            "Another adult takes the night feed. Earned, and the household honours it."),
        Unlock("apothecary-appointment-chain", "Method: Book the Next One Before Leaving", UnlockKind.Recipe, Apothecary, Standing.Revered, 8,
            "The next appointment is made before you leave the current one."),
        Unlock("apothecary-iron-stomach", "Iron Stomach", UnlockKind.Enhancement, Apothecary, Standing.Revered, 10,
            "Care work for another character grants one extra reputation."),
        Unlock("apothecary-the-shepherd", "The Shepherd's Lantern", UnlockKind.Cosmetic, Apothecary, Standing.Exalted, 25,
            "A portrait border. Nobody in this household was left behind."),
        Unlock("apothecary-guild-banner", "Incense of the Infirmary", UnlockKind.Consumable, Apothecary, Standing.Friendly, 4,
            "Burn it on a care-heavy day. For 24 hours, Infirmary quests grant one extra Healer's Mark and a quarter more experience."),
    ];

    public static string QuestIcon(string? iconKey) => iconKey switch
    {
        "lunchbox" => "🍱",
        "cooking-pot" => "🍲",
        "dishes" => "🍽️",
        "potion" => "🧪",
        "book" => "📖",
        "basket" => "🧺",
        "bottle" => "🍼",
        "scroll" => "📜",
        "coins" => "🪙",
        "mortar" => "⚗️",
        "violin" => "🎻",
        "bedroom" => "🛏️",
        "cradle" => "👶",
        "backpack" => "🎒",
        "bell" => "⏰",
        "dragon" => "🐉",
        "gift" => "🎁",
        "flame" => "🔥",
        "chest" => "📦",
        _ => "⚔️"
    };

    public static string UnlockIcon(UnlockKind kind) => kind switch
    {
        UnlockKind.Recipe => "📜",
        UnlockKind.Cosmetic => "👑",
        UnlockKind.Consumable => "🎟️",
        UnlockKind.Component => "🧰",
        UnlockKind.Enhancement => "✨",
        _ => "❔"
    };

    /// <summary>The guild a boost banner raises, or null for an ordinary unlock. See 6.7.</summary>
    public static SkillLineId? BoostGuild(UnlockId id) =>
        id.Value.EndsWith("-guild-banner", StringComparison.Ordinal)
            ? Unlocks.First(unlock => unlock.Id == id).SkillLine
            : null;

    public static string RarityClass(LootRarity rarity) => rarity switch
    {
        LootRarity.Common => "rarity-common",
        LootRarity.Rare => "rarity-rare",
        LootRarity.Epic => "rarity-epic",
        LootRarity.Unique => "rarity-unique",
        _ => "rarity-common"
    };

    private static UnlockDefinition Unlock(
        string id,
        string name,
        UnlockKind kind,
        SkillLineId skillLine,
        Standing standing,
        int cost,
        string description,
        params string[] requires) =>
        new(
            new UnlockId(id),
            name,
            kind,
            skillLine,
            standing,
            cost,
            description,
            [.. requires.Select(required => new UnlockId(required))]);
}
