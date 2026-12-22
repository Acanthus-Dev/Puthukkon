using System.Text.Json;
using System.Text.Json.Serialization;

namespace Puthukkon.Cli.Configuration;

/// <summary>Optional <c>puthukkon.json</c>. Command line options win over it, and it wins over <c>.editorconfig</c>.</summary>
internal sealed record ConfigFile
{
    public const string FileName = "puthukkon.json";

    [JsonPropertyName("$schema")]
    public string? Schema { get; init; }

    public string? Mode { get; init; }

    public string? Severity { get; init; }

    public IReadOnlyList<string> Rules { get; init; } = [];

    public IReadOnlyList<string> ExcludeRules { get; init; } = [];

    public string? Project { get; init; }

    public IReadOnlyList<string> Exclude { get; init; } = [];

    public string? Baseline { get; init; }

    public string? FailOn { get; init; }

    /// <summary>Other <c>puthukkon.*</c> keys, without the prefix, e.g. <c>"json.target": "system_text_json"</c>.</summary>
    public IReadOnlyDictionary<string, string> Options { get; init; } = new Dictionary<string, string>();

    /// <summary>Folder of the file; relative paths in it start here.</summary>
    [JsonIgnore]
    public string? Directory { get; init; }

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
    };

    /// <summary>Looks for the file next to the target and in its parent folders, up to the repository root.</summary>
    public static ConfigFile Find(string directory)
    {
        for (var current = new DirectoryInfo(directory); current is not null; current = current.Parent)
        {
            var path = Path.Combine(current.FullName, FileName);
            if (File.Exists(path))
                return Load(path);

            if (Path.Exists(Path.Combine(current.FullName, ".git")))
                break;
        }

        return new ConfigFile();
    }

    private static ConfigFile Load(string path)
    {
        try
        {
            var config = JsonSerializer.Deserialize<ConfigFile>(File.ReadAllText(path), Json) ?? new ConfigFile();
            return config with { Directory = Path.GetDirectoryName(path) };
        }
        catch (JsonException e)
        {
            throw CliException.Invalid($"{path} is not valid: {e.Message}");
        }
    }
}
