using Puthukkon.Core;

namespace Puthukkon.Cli.Configuration;

/// <summary>Turns rule IDs and category names into rules.</summary>
internal static class RuleSelection
{
    public static IReadOnlyList<RuleMetadata> Select(IReadOnlyList<string> include, IReadOnlyList<string> exclude)
    {
        var selected = include.Count == 0 ? RuleCatalog.All.ToHashSet() : Resolve(include);
        selected.ExceptWith(Resolve(exclude));
        if (selected.Count == 0)
            throw CliException.Invalid("No rules are left after applying the rule filters.");

        return [.. RuleCatalog.All.Where(selected.Contains)];
    }

    /// <summary>Splits comma lists and drops blanks, so <c>--rules a,b --rules c</c> works.</summary>
    public static IReadOnlyList<string> Split(IEnumerable<string>? values) =>
        [.. (values ?? []).SelectMany(v => v.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries))];

    private static HashSet<RuleMetadata> Resolve(IEnumerable<string> names)
    {
        var rules = new HashSet<RuleMetadata>();
        foreach (var name in names)
        {
            var matches = RuleCatalog.All
                .Where(r => Same(r.Id, name) || Same(r.Category, name))
                .ToList();
            if (matches.Count == 0)
            {
                var categories = string.Join(", ", RuleCatalog.All.Select(r => r.Category.ToLowerInvariant()).Distinct());
                throw CliException.Invalid($"Unknown rule or category '{name}'. Categories: {categories}. Run 'puthukkon rules' for all IDs.");
            }

            rules.UnionWith(matches);
        }

        return rules;
    }

    private static bool Same(string left, string right) => string.Equals(left, right, StringComparison.OrdinalIgnoreCase);
}
