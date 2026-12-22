using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.IO;
using System.Linq;

namespace Puthukkon.Core;

/// <summary>All rules, ordered by ID, read from <c>rules.json</c> (embedded in this assembly).</summary>
public static class RuleCatalog
{
    /// <summary>Every rule Puthukkon ships.</summary>
    public static readonly ImmutableArray<RuleMetadata> All = Load();

    private static readonly ImmutableDictionary<string, RuleMetadata> ById = All.ToImmutableDictionary(r => r.Id);

    /// <summary>Finds a rule by ID, or returns null.</summary>
    public static RuleMetadata? Find(string id) => ById.TryGetValue(id, out var rule) ? rule : null;

    private static ImmutableArray<RuleMetadata> Load()
    {
        using var stream = typeof(RuleCatalog).Assembly.GetManifestResourceStream("Puthukkon.Core.rules.json")
            ?? throw new InvalidOperationException("rules.json is not embedded in Puthukkon.Core.");
        using var reader = new StreamReader(stream);
        return RulesFile.Parse(reader.ReadToEnd());
    }
}

/// <summary>Reads <c>rules.json</c>. Strict: unknown keys or values are errors, so a typo cannot silently drop a rule.</summary>
public static class RulesFile
{
    private static readonly string[] RuleKeys =
        [
            "id", "category", "title", "severity", "fix", "requires", "tier", "implementation", "enabledByDefault", "usages",
            "skipObsolete", "onlyIfTypeExists", "addPackage",
        ];

    private static readonly string[] UsageKeys = ["kind", "type", "members"];

    private static readonly string[] PackageKeys = ["package", "unlessTypeExists"];

    /// <summary>Parses the file.</summary>
    /// <exception cref="FormatException">The file is not valid; the message names the rule and the key.</exception>
    public static ImmutableArray<RuleMetadata> Parse(string json)
    {
        if (MiniJson.Parse(json) is not Dictionary<string, object?> root || root.Keys.Any(k => k is not ("$schema" or "rules")))
            throw new FormatException("rules.json: expected an object with \"rules\".");
        if (!root.TryGetValue("rules", out var list) || list is not List<object?> rules)
            throw new FormatException("rules.json: \"rules\" must be a list.");

        var builder = ImmutableArray.CreateBuilder<RuleMetadata>(rules.Count);
        foreach (var item in rules)
            builder.Add(ReadRule(item as Dictionary<string, object?> ?? throw new FormatException("rules.json: every rule must be an object.")));

        return builder.MoveToImmutable();
    }

    private static RuleMetadata ReadRule(Dictionary<string, object?> rule)
    {
        var id = rule.TryGetValue("id", out var value) && value is string text ? text : throw new FormatException("rules.json: a rule has no \"id\".");
        string Where(string key) => $"rules.json, {id}, \"{key}\"";

        foreach (var key in rule.Keys.Where(k => Array.IndexOf(RuleKeys, k) < 0))
            throw new FormatException($"{Where(key)}: unknown key. Allowed: {string.Join(", ", RuleKeys)}.");

        string Text(string key, bool required = true)
        {
            if (rule.TryGetValue(key, out var v) && v is string s && s.Length > 0)
                return s;
            if (!required && !rule.ContainsKey(key))
                return "";
            throw new FormatException($"{Where(key)}: must be a non-empty string.");
        }

        T Choice<T>(string key, params (string Name, T Value)[] choices)
        {
            var name = Text(key);
            foreach (var choice in choices)
            {
                if (choice.Name == name)
                    return choice.Value;
            }

            throw new FormatException($"{Where(key)}: \"{name}\" is not one of {string.Join(", ", choices.Select(c => c.Name))}.");
        }

        bool Flag(string key, bool fallback) => !rule.TryGetValue(key, out var flag)
            ? fallback
            : flag as bool? ?? throw new FormatException($"{Where(key)}: must be true or false.");

        var enabled = Flag("enabledByDefault", true);

        var implementation = Choice(
            "implementation", ("json", RuleImplementation.Json), ("checks", RuleImplementation.Checks), ("class", RuleImplementation.Class));
        var usages = ReadUsages(rule, Where("usages"));
        if (implementation == RuleImplementation.Json && usages.IsEmpty)
            throw new FormatException($"{Where("usages")}: a rule with \"implementation\": \"json\" must list the APIs it looks for.");
        if (implementation != RuleImplementation.Json && !usages.IsEmpty)
            throw new FormatException($"{Where("usages")}: only rules with \"implementation\": \"json\" list usages.");

        var skipObsolete = Flag("skipObsolete", false);
        var onlyIfTypeExists = Text("onlyIfTypeExists", required: false);
        var addPackage = ReadPackageNote(rule, Where("addPackage"));
        var tier = Choice(
            "tier", ("usage", RuleTier.Usage), ("usage-filter", RuleTier.UsageFilter), ("checks", RuleTier.Checks), ("complex", RuleTier.Complex));

        // The filters are what makes a json rule Tier 1b, so the two must agree.
        var hasFilters = skipObsolete || onlyIfTypeExists.Length > 0 || addPackage is not null;
        if (hasFilters && implementation != RuleImplementation.Json)
            throw new FormatException($"{Where("implementation")}: only rules with \"implementation\": \"json\" use skipObsolete, onlyIfTypeExists or addPackage.");
        if (implementation == RuleImplementation.Json && tier != (hasFilters ? RuleTier.UsageFilter : RuleTier.Usage))
        {
            throw new FormatException(hasFilters
                ? $"{Where("tier")}: a json rule with skipObsolete, onlyIfTypeExists or addPackage is \"usage-filter\"."
                : $"{Where("tier")}: a json rule without skipObsolete, onlyIfTypeExists or addPackage is \"usage\".");
        }

        return new RuleMetadata(
            id,
            Text("category"),
            Text("title"),
            Choice("severity", ("info", RuleSeverity.Info), ("suggestion", RuleSeverity.Suggestion), ("warning", RuleSeverity.Warning)),
            Choice("fix", ("hint", FixKind.Hint), ("automatic", FixKind.Automatic), ("behaviour-note", FixKind.BehaviourNote)),
            Text("requires", required: false))
        {
            Tier = tier,
            Implementation = implementation,
            EnabledByDefault = enabled,
            Usages = usages,
            SkipObsolete = skipObsolete,
            OnlyIfTypeExists = onlyIfTypeExists,
            AddPackage = addPackage,
        };
    }

    private static PackageNote? ReadPackageNote(Dictionary<string, object?> rule, string where)
    {
        if (!rule.TryGetValue("addPackage", out var value))
            return null;
        if (value is not Dictionary<string, object?> note || note.Keys.Any(k => Array.IndexOf(PackageKeys, k) < 0)
            || !note.TryGetValue("package", out var package) || package is not string { Length: > 0 } name
            || !note.TryGetValue("unlessTypeExists", out var type) || type is not string { Length: > 0 } unless)
        {
            throw new FormatException($"{where}: must be an object with \"package\" (the NuGet package) and \"unlessTypeExists\" (a type from it).");
        }

        return new PackageNote(name, unless);
    }

    private static ImmutableArray<Usage> ReadUsages(Dictionary<string, object?> rule, string where)
    {
        if (!rule.TryGetValue("usages", out var value))
            return ImmutableArray<Usage>.Empty;
        if (value is not List<object?> list)
            throw new FormatException($"{where}: must be a list.");

        var builder = ImmutableArray.CreateBuilder<Usage>();
        foreach (var item in list)
        {
            if (item is not Dictionary<string, object?> usage || usage.Keys.Any(k => Array.IndexOf(UsageKeys, k) < 0))
                throw new FormatException($"{where}: every usage is an object with {string.Join(", ", UsageKeys)}.");

            var kind = (usage.TryGetValue("kind", out var k) ? k as string : null) switch
            {
                "new" => UsageKind.New,
                "call" => UsageKind.Call,
                "member" => UsageKind.Member,
                "derive" => UsageKind.Derive,
                "attribute" => UsageKind.Attribute,
                _ => throw new FormatException($"{where}: \"kind\" must be one of new, call, member, derive, attribute."),
            };
            var type = usage.TryGetValue("type", out var t) && t is string name && name.Length > 0
                ? name
                : throw new FormatException($"{where}: \"type\" must be the metadata name of a type, e.g. System.Collections.ArrayList.");

            var members = ImmutableArray<string>.Empty;
            if (usage.TryGetValue("members", out var m))
            {
                if (kind is not (UsageKind.Call or UsageKind.Member))
                    throw new FormatException($"{where}: only \"call\" and \"member\" usages name members.");
                if (m is not List<object?> names || names.Count == 0 || names.Any(n => n is not string { Length: > 0 }))
                    throw new FormatException($"{where}: \"members\" must be a list of names.");

                members = names.Cast<string>().ToImmutableArray();
            }

            builder.Add(new Usage(kind, type, members));
        }

        return builder.ToImmutable();
    }
}
