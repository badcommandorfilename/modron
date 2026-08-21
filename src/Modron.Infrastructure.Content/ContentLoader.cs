using System.Collections.Immutable;
using Modron.Domain.Identity;
using Modron.Domain.Reputation;
using Modron.Domain.Rewards;
using Modron.Infrastructure.Content.Files;
using YamlDotNet.Core;
using YamlDotNet.Serialization;
using YamlDotNet.Serialization.NamingConventions;

namespace Modron.Infrastructure.Content;

/// <summary>Reads content files. Strict: an unknown or missing field fails the load.</summary>
public sealed class ContentLoader
{
    private static readonly IDeserializer Yaml = new DeserializerBuilder()
        .WithNamingConvention(CamelCaseNamingConvention.Instance)
        .WithEnforceRequiredMembers()
        .Build();

    public ImmutableArray<UnlockDefinition> LoadUnlocks(string yaml, string file)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(yaml);
        ArgumentException.ThrowIfNullOrWhiteSpace(file);

        var parsed = Parse<UnlockFile>(yaml, file);

        if (string.IsNullOrWhiteSpace(parsed.SkillLine))
        {
            throw new ContentLoadException(file, "the 'skillLine' field is required.");
        }

        if (parsed.Unlocks is null || parsed.Unlocks.Count == 0)
        {
            throw new ContentLoadException(file, "the 'unlocks' list is required and cannot be empty.");
        }

        var skillLine = new SkillLineId(parsed.SkillLine);
        var seen = new HashSet<string>(StringComparer.Ordinal);
        var definitions = ImmutableArray.CreateBuilder<UnlockDefinition>(parsed.Unlocks.Count);

        foreach (var entry in parsed.Unlocks)
        {
            var definition = ToDefinition(entry, skillLine, file);

            if (!seen.Add(definition.Id.Value))
            {
                throw new ContentLoadException(
                    file,
                    $"the identifier '{definition.Id}' appears more than once.");
            }

            definitions.Add(definition);
        }

        var result = definitions.ToImmutable();

        RequirePrerequisitesExist(result, file);

        return result;
    }

    private static void RequirePrerequisitesExist(ImmutableArray<UnlockDefinition> unlocks, string file)
    {
        var known = unlocks.Select(unlock => unlock.Id).ToHashSet();

        foreach (var unlock in unlocks)
        {
            foreach (var required in unlock.Requires.Where(required => !known.Contains(required)))
            {
                throw new ContentLoadException(
                    file,
                    $"'{unlock.Id}' requires '{required}', which is not defined in this file.");
            }
        }
    }

    private static UnlockDefinition ToDefinition(UnlockEntry entry, SkillLineId skillLine, string file)
    {
        if (string.IsNullOrWhiteSpace(entry.Id))
        {
            throw new ContentLoadException(file, "an unlock has no 'id'.");
        }

        if (string.IsNullOrWhiteSpace(entry.Name))
        {
            throw new ContentLoadException(file, $"'{entry.Id}' has no 'name'.");
        }

        if (entry.Cost is null)
        {
            throw new ContentLoadException(file, $"'{entry.Id}' has no 'cost'.");
        }

        if (entry.Cost <= 0)
        {
            throw new ContentLoadException(
                file,
                $"'{entry.Id}' has a cost of {entry.Cost}. An unlock must cost at least one token.");
        }

        return new UnlockDefinition(
            new UnlockId(entry.Id),
            entry.Name,
            ParseKind(entry.Kind, entry.Id, file),
            skillLine,
            ParseStanding(entry.Standing, entry.Id, file),
            entry.Cost.Value,
            entry.Description ?? string.Empty,
            [.. (entry.Requires ?? []).Select(required => new UnlockId(required))]);
    }

    private static UnlockKind ParseKind(string? kind, string id, string file)
    {
        if (string.IsNullOrWhiteSpace(kind))
        {
            throw new ContentLoadException(file, $"'{id}' has no 'kind'.");
        }

        return Enum.TryParse<UnlockKind>(kind, ignoreCase: true, out var parsed)
            ? parsed
            : throw new ContentLoadException(
                file,
                $"'{id}' has the kind '{kind}', which is not one of {KnownNames<UnlockKind>()}.");
    }

    private static Standing ParseStanding(string? standing, string id, string file)
    {
        if (string.IsNullOrWhiteSpace(standing))
        {
            throw new ContentLoadException(file, $"'{id}' has no 'standing'.");
        }

        return ReputationLadder.Default.Standings
                   .FirstOrDefault(known => string.Equals(known.Id, standing, StringComparison.OrdinalIgnoreCase))
               ?? throw new ContentLoadException(
                   file,
                   $"'{id}' has the standing '{standing}', which is not one of {KnownStandingNames()}.");
    }

    private static string KnownNames<TEnum>() where TEnum : struct, Enum =>
        string.Join(", ", Enum.GetNames<TEnum>().Select(name => name.ToLowerInvariant()));

    private static string KnownStandingNames() =>
        string.Join(", ", ReputationLadder.Default.Standings.Select(standing => standing.Id));

    private static T Parse<T>(string yaml, string file)
    {
        try
        {
            return Yaml.Deserialize<T>(yaml)
                   ?? throw new ContentLoadException(file, "the file is empty.");
        }
        catch (YamlException exception)
        {
            throw new ContentLoadException(file, exception.Message, exception);
        }
    }
}
