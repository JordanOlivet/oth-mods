using System;
using System.Collections.Generic;
using System.Linq;

namespace OthMods.MissingMembers;

/// <summary>A reference the game cannot satisfy, where the mod uses it, and what the game has of that name now.</summary>
internal sealed record Finding(string Description, IReadOnlyList<string> Locations, IReadOnlyList<string> GameHasNow);

internal static class Checker
{
    /// <summary>
    /// The references the game lacks, one finding per distinct reference. A member of a type the game lacks is
    /// reported as that type, so one removed type gives one finding.
    /// </summary>
    public static IReadOnlyList<Finding> Check(GameIndex game, IEnumerable<Reference> references)
    {
        var locations = new Dictionary<string, List<string>>();
        var nearby = new Dictionary<string, IReadOnlyList<string>>();
        foreach (Reference reference in references)
        {
            if (game.Has(reference))
                continue;
            Reference missing = game.HasType(reference.TypeName, reference.Assembly)
                ? reference
                : Reference.ToType(reference.TypeName, reference.Assembly, reference.Location);
            string description = missing.Describe();
            if (!locations.TryGetValue(description, out List<string>? where))
            {
                where = new List<string>();
                locations[description] = where;
                nearby[description] = GameHasNow(game, missing);
            }
            if (!where.Contains(missing.Location))
                where.Add(missing.Location);
        }
        return locations
            .OrderBy(pair => pair.Key, StringComparer.Ordinal)
            .Select(pair => new Finding(pair.Key, pair.Value, nearby[pair.Key]))
            .ToList();
    }

    private static IReadOnlyList<string> GameHasNow(GameIndex game, Reference missing) => missing.Kind switch
    {
        ReferenceKind.Method => game.MethodsNamed(missing.TypeName, missing.Assembly, missing.MemberName!),
        ReferenceKind.Type => game.AssembliesOf(missing.TypeName).Select(assembly => $"{missing.TypeName} in {assembly}").ToList(),
        _ => Array.Empty<string>(),
    };
}
