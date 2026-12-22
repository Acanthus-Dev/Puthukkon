using System.Text.Json;
using System.Text.Json.Serialization;
using Puthukkon.Core;

namespace Puthukkon.Cli.Model;

/// <summary>Severity in reports. <c>Error</c> only appears when a project raises a rule to error.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ReportSeverity>))]
internal enum ReportSeverity
{
    [JsonStringEnumMemberName("info")]
    Info,

    [JsonStringEnumMemberName("suggestion")]
    Suggestion,

    [JsonStringEnumMemberName("warning")]
    Warning,

    [JsonStringEnumMemberName("error")]
    Error,
}

/// <summary>One finding. Lines and columns are 1-based; the file is relative to the report root.</summary>
internal sealed record Finding(
    string RuleId,
    ReportSeverity Severity,
    string File,
    int Line,
    int Column,
    int EndLine,
    int EndColumn,
    string Message,
    bool Fixable,
    string Fingerprint,
    string? Key = null);

/// <summary>Modernization score, 0 to 100.</summary>
internal sealed record Score(double Value, double WeightedFindings, int Lines, IReadOnlyDictionary<string, double> Categories);

/// <summary>A project with its findings.</summary>
internal sealed record ProjectReport(string Name, string Path, IReadOnlyList<string> Frameworks, Score Score, IReadOnlyList<Finding> Findings);

/// <summary>Difference with an earlier report.</summary>
internal sealed record Comparison(
    int New, int Fixed, int Remaining, double PreviousScore, double ScoreChange, DateTimeOffset PreviousTimestamp, IReadOnlyList<string> NewFindings);

/// <summary>The JSON report; every other format is rendered from it.</summary>
internal sealed record Report(
    int SchemaVersion,
    string ToolVersion,
    DateTimeOffset Timestamp,
    string Solution,
    string Mode,
    Score Score,
    IReadOnlyList<ProjectReport> Projects,
    int Suppressed = 0,
    Comparison? Comparison = null)
{
    public const int CurrentSchemaVersion = 1;

    public const string FileName = "puthukkon-report.json";

    /// <summary>Settings of all JSON files Puthukkon writes. LF line ends keep them identical on every OS.</summary>
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        NewLine = "\n",
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
    };

    [JsonIgnore]
    public IEnumerable<Finding> Findings => Projects.SelectMany(p => p.Findings);

    public static Report Load(string path)
    {
        if (!File.Exists(path))
            throw CliException.Invalid($"{path} does not exist.");

        Report? report;
        try
        {
            report = JsonSerializer.Deserialize<Report>(File.ReadAllText(path), Json);
        }
        catch (JsonException e)
        {
            throw CliException.Invalid($"{path} is not a Puthukkon report: {e.Message}");
        }

        if (report is null || report.SchemaVersion != CurrentSchemaVersion)
            throw CliException.Invalid($"{path} has schema version {report?.SchemaVersion}; this version reads {CurrentSchemaVersion}.");

        return report;
    }
}

/// <summary>Severity and weight helpers.</summary>
internal static class Severities
{
    public static ReportSeverity ToReport(this RuleSeverity severity) => severity switch
    {
        RuleSeverity.Warning => ReportSeverity.Warning,
        RuleSeverity.Suggestion => ReportSeverity.Suggestion,
        _ => ReportSeverity.Info,
    };

    public static double Weight(this ReportSeverity severity) => RuleMetadata.WeightOf(severity switch
    {
        ReportSeverity.Info => RuleSeverity.Info,
        ReportSeverity.Suggestion => RuleSeverity.Suggestion,
        _ => RuleSeverity.Warning,
    });
}
