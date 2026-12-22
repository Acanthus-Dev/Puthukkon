using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Puthukkon.Cli.Model;

/// <summary>An accepted finding. The fingerprint ignores line numbers, so unrelated edits do not make it "new".</summary>
internal sealed record BaselineEntry(string RuleId, string File, string Fingerprint, int Count);

/// <summary>Findings that existed when the CI gate was introduced.</summary>
internal sealed record BaselineFile(int SchemaVersion, IReadOnlyList<BaselineEntry> Findings)
{
    public const string DefaultName = ".puthukkon-baseline.json";

    public static BaselineFile From(IEnumerable<Finding> findings) => new(1,
        [.. findings
            .GroupBy(f => (f.RuleId, f.File, f.Fingerprint))
            .Select(g => new BaselineEntry(g.Key.RuleId, g.Key.File, g.Key.Fingerprint, g.Count()))
            .OrderBy(e => e.File, StringComparer.Ordinal)
            .ThenBy(e => e.RuleId, StringComparer.Ordinal)
            .ThenBy(e => e.Fingerprint, StringComparer.Ordinal)]);

    public static BaselineFile Load(string path)
    {
        if (!File.Exists(path))
            throw CliException.Invalid($"Baseline {path} does not exist. Create it with 'puthukkon baseline'.");

        try
        {
            var file = JsonSerializer.Deserialize<BaselineFile>(File.ReadAllText(path), Report.Json);
            return file is { SchemaVersion: 1 } ? file : throw CliException.Invalid($"{path} was written by another version of Puthukkon.");
        }
        catch (JsonException e)
        {
            throw CliException.Invalid($"{path} is not a baseline file: {e.Message}");
        }
    }

    public void Save(string path) => File.WriteAllText(path, JsonSerializer.Serialize(this, Report.Json) + "\n");

    /// <summary>Hash of rule, file and the flagged code without whitespace.</summary>
    public static string Fingerprint(string ruleId, string file, string code)
    {
        var text = $"{ruleId}\n{file}\n{string.Concat(code.Where(c => !char.IsWhiteSpace(c)))}";
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)))[..16];
    }
}

/// <summary>Matches findings of two runs. Equal findings in one file are matched by count.</summary>
internal sealed class FindingMatcher
{
    private readonly Dictionary<string, int> _known = [];

    public FindingMatcher(IEnumerable<BaselineEntry> entries)
    {
        foreach (var entry in entries)
            _known[entry.Fingerprint] = _known.GetValueOrDefault(entry.Fingerprint) + entry.Count;
    }

    /// <summary>True when the finding was known; every known finding can be used once.</summary>
    public bool TryMatch(Finding finding)
    {
        if (_known.GetValueOrDefault(finding.Fingerprint) == 0)
            return false;

        _known[finding.Fingerprint]--;
        return true;
    }

    public int Unmatched => _known.Values.Sum();
}
