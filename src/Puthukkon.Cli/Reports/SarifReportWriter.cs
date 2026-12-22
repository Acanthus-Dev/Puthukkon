using System.Text.Json.Nodes;
using Puthukkon.Cli.Model;
using Puthukkon.Core;

namespace Puthukkon.Cli.Reports;

/// <summary>SARIF 2.1.0 for GitHub code scanning and the Azure DevOps SARIF viewer.</summary>
internal sealed class SarifReportWriter : IReportWriter
{
    private const string Root = "SRCROOT";

    public string FileName => "puthukkon.sarif";

    public string Render(Report report)
    {
        var rules = report.Findings.Select(f => f.RuleId).Distinct().Order(StringComparer.Ordinal).ToList();
        var log = new JsonObject
        {
            ["$schema"] = "https://json.schemastore.org/sarif-2.1.0.json",
            ["version"] = "2.1.0",
            ["runs"] = new JsonArray(new JsonObject
            {
                ["tool"] = new JsonObject
                {
                    ["driver"] = new JsonObject
                    {
                        ["name"] = "Puthukkon",
                        ["semanticVersion"] = report.ToolVersion,
                        ["informationUri"] = "https://github.com/SamuraiKenshin/Puthukkon",
                        ["rules"] = new JsonArray([.. rules.Select(Rule)]),
                    },
                },
                ["columnKind"] = "utf16CodeUnits",
                ["results"] = new JsonArray([.. report.Findings.Select(f => Result(f, rules.IndexOf(f.RuleId)))]),
            }),
        };
        return log.ToJsonString(Report.Json) + "\n";
    }

    private static JsonNode Rule(string id)
    {
        var rule = RuleCatalog.Find(id);
        return new JsonObject
        {
            ["id"] = id,
            ["shortDescription"] = new JsonObject { ["text"] = rule?.Title ?? id },
            ["helpUri"] = HelpLinks.For(id),
            ["defaultConfiguration"] = new JsonObject { ["level"] = Level(rule?.Severity.ToReport() ?? ReportSeverity.Suggestion) },
            ["properties"] = new JsonObject { ["category"] = rule?.Category },
        };
    }

    private static JsonNode Result(Finding finding, int ruleIndex) => new JsonObject
    {
        ["ruleId"] = finding.RuleId,
        ["ruleIndex"] = ruleIndex,
        ["level"] = Level(finding.Severity),
        ["message"] = new JsonObject { ["text"] = finding.Message },
        ["locations"] = new JsonArray(new JsonObject
        {
            ["physicalLocation"] = new JsonObject
            {
                ["artifactLocation"] = new JsonObject
                {
                    ["uri"] = string.Join('/', finding.File.Split('/').Select(s => s == ".." ? s : Uri.EscapeDataString(s))),
                    ["uriBaseId"] = Root,
                },
                ["region"] = new JsonObject
                {
                    ["startLine"] = finding.Line,
                    ["startColumn"] = finding.Column,
                    ["endLine"] = finding.EndLine,
                    ["endColumn"] = finding.EndColumn,
                },
            },
        }),
        ["partialFingerprints"] = new JsonObject { ["puthukkon/v1"] = finding.Fingerprint },
        ["properties"] = new JsonObject { ["fixable"] = finding.Fixable },
    };

    private static string Level(ReportSeverity severity) => severity switch
    {
        ReportSeverity.Error => "error",
        ReportSeverity.Warning => "warning",
        _ => "note",
    };
}
