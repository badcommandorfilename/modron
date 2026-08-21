using FluentAssertions;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Modron.Domain.Skills;
using Modron.Infrastructure.Content;
using Xunit;

namespace Modron.Infrastructure.Content.Tests;

// Covers GD-27 from docs/GAME_DESIGN.md: a bad content file fails the load loudly.
public sealed class UnlockFileLoaderTests
{
    private static readonly ContentLoader Loader = new();

    [Fact]
    public void GivenAValidUnlockFile_WhenItIsLoaded_ThenEveryUnlockIsRead()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-scrambled-eggs
                name: "Recipe: Scrambled Eggs"
                kind: recipe
                standing: neutral
                cost: 3
                description: Low heat, constant stirring.
              - id: cooking-recipe-fresh-bread
                name: "Recipe: Fresh Bread"
                kind: recipe
                standing: friendly
                cost: 3
                requires: [cooking-recipe-scrambled-eggs]
                description: Flour, water, salt, yeast.
            """;

        var unlocks = Loader.LoadUnlocks(yaml, "cooking.yaml");

        unlocks.Should().HaveCount(2);
        unlocks[0].Name.Should().Be("Recipe: Scrambled Eggs");
        unlocks[0].SkillLine.Should().Be(SkillLineCatalogue.Cooking);
        unlocks[0].RequiredStanding.Should().Be(Standing.Neutral);
        unlocks[0].Cost.Should().Be(3);
        unlocks[1].RequiredStanding.Should().Be(Standing.Friendly);
        unlocks[1].Requires.Should().Equal(new UnlockId("cooking-recipe-scrambled-eggs"));
    }

    [Fact]
    public void GivenAnUnlockFile_WhenEachKindIsUsed_ThenEveryKindIsRead()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: a
                name: A recipe
                kind: recipe
                standing: neutral
                cost: 3
                description: d
              - id: b
                name: A cosmetic
                kind: cosmetic
                standing: neutral
                cost: 3
                description: d
              - id: c
                name: A consumable
                kind: consumable
                standing: neutral
                cost: 3
                description: d
              - id: d
                name: A component
                kind: component
                standing: neutral
                cost: 3
                description: d
              - id: e
                name: An enhancement
                kind: enhancement
                standing: neutral
                cost: 3
                description: d
            """;

        var unlocks = Loader.LoadUnlocks(yaml, "cooking.yaml");

        unlocks.Select(unlock => unlock.Kind).Should().Equal(
            UnlockKind.Recipe,
            UnlockKind.Cosmetic,
            UnlockKind.Consumable,
            UnlockKind.Component,
            UnlockKind.Enhancement);
    }

    [Fact]
    public void GivenAnUnknownStanding_WhenTheFileIsLoaded_ThenTheLoadFailsAndNamesTheFile()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-x
                name: A recipe
                kind: recipe
                standing: beloved
                cost: 3
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>()
            .WithMessage("*cooking.yaml*")
            .WithMessage("*beloved*");
    }

    [Fact]
    public void GivenAnUnknownKind_WhenTheFileIsLoaded_ThenTheLoadFails()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-mount
                name: A mount
                kind: mount
                standing: neutral
                cost: 3
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>().WithMessage("*mount*");
    }

    [Fact]
    public void GivenAMissingName_WhenTheFileIsLoaded_ThenTheLoadFailsAndNamesTheIdentifier()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-nameless
                kind: recipe
                standing: neutral
                cost: 3
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>()
            .WithMessage("*cooking-recipe-nameless*");
    }

    [Fact]
    public void GivenACostOfZero_WhenTheFileIsLoaded_ThenTheLoadFails()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-free
                name: A free recipe
                kind: recipe
                standing: neutral
                cost: 0
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>();
    }

    [Fact]
    public void GivenAPrerequisiteThatDoesNotExist_WhenTheFileIsLoaded_ThenTheLoadFailsAndNamesIt()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-lamb
                name: A recipe
                kind: recipe
                standing: honored
                cost: 5
                requires: [cooking-recipe-that-does-not-exist]
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>()
            .WithMessage("*cooking-recipe-that-does-not-exist*");
    }

    [Fact]
    public void GivenADuplicateIdentifier_WhenTheFileIsLoaded_ThenTheLoadFails()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-eggs
                name: A recipe
                kind: recipe
                standing: neutral
                cost: 3
                description: d
              - id: cooking-recipe-eggs
                name: The same recipe again
                kind: recipe
                standing: neutral
                cost: 3
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>()
            .WithMessage("*cooking-recipe-eggs*");
    }

    [Fact]
    public void GivenAnUnknownField_WhenTheFileIsLoaded_ThenTheLoadFails()
    {
        const string yaml = """
            skillLine: cooking
            unlocks:
              - id: cooking-recipe-eggs
                name: A recipe
                kind: recipe
                standing: neutral
                cost: 3
                description: d
                rarity: legendary
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>().WithMessage("*rarity*");
    }

    [Fact]
    public void GivenAMissingSkillLine_WhenTheFileIsLoaded_ThenTheLoadFails()
    {
        const string yaml = """
            unlocks:
              - id: cooking-recipe-eggs
                name: A recipe
                kind: recipe
                standing: neutral
                cost: 3
                description: d
            """;

        var load = () => Loader.LoadUnlocks(yaml, "cooking.yaml");

        load.Should().Throw<ContentLoadException>().WithMessage("*skillLine*");
    }
}
