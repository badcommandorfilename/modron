using FluentAssertions;
using Modron.Domain.Rewards;
using Modron.Infrastructure.Content;
using Xunit;

namespace Modron.Infrastructure.Content.Tests;

// Loads the real files in content/. A typo in shipped content fails here, not in production.
public sealed class ShippedContentTests
{
    private static readonly ContentLoader Loader = new();

    private static readonly string ContentRoot = FindContentRoot();

    public static TheoryData<string> UnlockFiles =>
    [
        "cooking",
        "provisioning",
        "housekeeping",
        "scholar",
        "ledger",
        "apothecary"
    ];

    [Theory]
    [MemberData(nameof(UnlockFiles))]
    public void GivenAShippedUnlockFile_WhenItIsLoaded_ThenItParsesAndValidates(string skillLine)
    {
        var path = Path.Combine(ContentRoot, "unlocks", $"{skillLine}.yaml");

        var unlocks = Loader.LoadUnlocks(File.ReadAllText(path), $"{skillLine}.yaml");

        unlocks.Should().NotBeEmpty();
        unlocks.Should().AllSatisfy(unlock =>
        {
            unlock.Name.Should().NotBeNullOrWhiteSpace();
            unlock.Description.Should().NotBeNullOrWhiteSpace();
            unlock.Cost.Should().BeGreaterThan(0);
        });
    }

    [Fact]
    public void GivenTheCookingFile_WhenItIsLoaded_ThenTheRecipeChainReachesExalted()
    {
        var unlocks = Loader.LoadUnlocks(
            File.ReadAllText(Path.Combine(ContentRoot, "unlocks", "cooking.yaml")),
            "cooking.yaml");

        var recipes = unlocks.Where(unlock => unlock.Kind == UnlockKind.Recipe).ToArray();

        recipes.Should().HaveCountGreaterOrEqualTo(9);
        recipes.Select(recipe => recipe.RequiredStanding.Id).Distinct()
            .Should().Contain(["neutral", "friendly", "honored", "revered", "exalted"]);
    }

    [Fact]
    public void GivenTheCookingFile_WhenItIsLoaded_ThenEveryUnlockKindIsRepresented()
    {
        var unlocks = Loader.LoadUnlocks(
            File.ReadAllText(Path.Combine(ContentRoot, "unlocks", "cooking.yaml")),
            "cooking.yaml");

        unlocks.Select(unlock => unlock.Kind).Distinct().Should().Contain(
        [
            UnlockKind.Recipe,
            UnlockKind.Component,
            UnlockKind.Consumable,
            UnlockKind.Enhancement,
            UnlockKind.Cosmetic
        ]);
    }

    private static string FindContentRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, "content");

            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("The content directory was not found above the test output.");
    }
}
