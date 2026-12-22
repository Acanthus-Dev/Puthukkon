using System.Globalization;
using System.Net;
using System.Text;
using Puthukkon.Cli.Model;
using Puthukkon.Core;

namespace Puthukkon.Cli.Reports;

/// <summary>One self-contained file: no scripts, fonts or images from elsewhere.</summary>
internal sealed class HtmlReportWriter : IReportWriter
{
    private const int TopFiles = 10;

    private readonly StringBuilder _html = new();

    public string FileName => "puthukkon-report.html";

    public string Render(Report report)
    {
        _html.Clear();
        var findings = report.Findings.ToList();
        Add($"""
            <!DOCTYPE html>
            <html lang="en">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>{E(report.Solution)} · Puthukkon report</title>
            <style>
            {Resource("report.css")}</style>
            </head>
            <body>
            <main>
            <header>
            <h1>{E(report.Solution)}</h1>
            <p class="muted">Puthukkon {E(report.ToolVersion)} · {report.Timestamp.ToString("yyyy-MM-dd HH:mm 'UTC'", CultureInfo.InvariantCulture)} · mode: {E(report.Mode)}</p>
            </header>
            """);
        Tiles(report, findings);
        Projects(report);
        Charts(findings);
        Rules(findings);
        Add($"""
            </main>
            <script>
            {Resource("report.js")}</script>
            </body>
            </html>
            """);
        return _html.ToString();
    }

    private void Tiles(Report report, List<Finding> findings)
    {
        var trend = report.Comparison is { } c
            ? $"{c.ScoreChange.ToString("+0.0;-0.0;±0.0", CultureInfo.InvariantCulture)} since {c.PreviousTimestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}"
            : "out of 100";
        Add($"""
            <section class="tiles" aria-label="Summary">
            <div class="tile hero"><span class="label">Modernization score</span><span class="value">{N(report.Score.Value)}</span>{Meter(report.Score.Value)}<span class="muted">{trend}</span></div>
            """);
        Tile("Findings", findings.Count, report.Suppressed > 0 ? $"{report.Suppressed} more in the baseline" : $"in {findings.Select(f => f.File).Distinct().Count()} files");
        Tile("With automatic fix", findings.Count(f => f.Fixable), "puthukkon fix --rules …");
        Tile("Warnings", findings.Count(f => f.Severity >= ReportSeverity.Warning), "fix these first");
        if (report.Comparison is { } comparison)
            Tile("New since last report", comparison.New, $"{comparison.Fixed} fixed, {comparison.Remaining} remaining");
        Add("</section>");
    }

    private void Tile(string label, int value, string note) =>
        Add($"""<div class="tile"><span class="label">{E(label)}</span><span class="value">{value}</span><span class="muted">{E(note)}</span></div>""");

    private void Projects(Report report)
    {
        Add("""<section><h2>Projects</h2><div class="scroll"><table><thead><tr><th>Project</th><th class="num">Score</th><th class="wide"></th><th class="num">Findings</th><th class="num">Lines</th></tr></thead><tbody>""");
        foreach (var project in report.Projects.OrderBy(p => p.Score.Value).ThenBy(p => p.Path, StringComparer.Ordinal))
            Add($"""<tr><td>{E(project.Name)}</td><td class="num">{N(project.Score.Value)}</td><td class="wide">{Meter(project.Score.Value)}</td><td class="num">{project.Findings.Count}</td><td class="num">{project.Score.Lines}</td></tr>""");
        Add("</tbody></table></div></section>");
    }

    private void Charts(List<Finding> findings)
    {
        if (findings.Count == 0)
            return;

        Add("""<section class="columns">""");
        Bars("Findings by category", findings.GroupBy(f => RuleCatalog.Find(f.RuleId)?.Category ?? "Other"), int.MaxValue);
        Bars("Files with the most findings", findings.GroupBy(f => f.File), TopFiles);
        Add("</section>");
    }

    /// <summary>A horizontal bar list. Every row carries its name and value as text, so it doubles as the table view.</summary>
    private void Bars(string title, IEnumerable<IGrouping<string, Finding>> groups, int limit)
    {
        var rows = groups.OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Take(limit).ToList();
        var max = rows[0].Count();
        Add($"""<div class="card"><h2>{E(title)}</h2><table class="bars"><tbody>""");
        foreach (var row in rows)
        {
            var width = (100d * row.Count() / max).ToString("0.#", CultureInfo.InvariantCulture);
            var detail = string.Join(", ", row.GroupBy(f => f.RuleId).OrderByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal).Select(g => $"{g.Key}: {g.Count()}"));
            Add($"""<tr title="{E(detail)}"><th scope="row">{E(row.Key)}</th><td class="wide"><span class="bar" style="width:{width}%"></span></td><td class="num">{row.Count()}</td></tr>""");
        }

        Add("</tbody></table></div>");
    }

    private void Rules(List<Finding> findings)
    {
        if (findings.Count == 0)
        {
            Add("<section><h2>Findings</h2><p>No findings.</p></section>");
            return;
        }

        Add("""<section><h2>Findings</h2><label class="filter">Filter <input id="filter" type="search" placeholder="rule, file or message"></label>""");
        foreach (var group in findings.GroupBy(f => f.RuleId).OrderByDescending(g => g.Max(f => f.Severity)).ThenByDescending(g => g.Count()).ThenBy(g => g.Key, StringComparer.Ordinal))
        {
            var rule = RuleCatalog.Find(group.Key);
            Add($"""
                <details class="card rule">
                <summary><strong>{E(group.Key)}</strong> {E(rule?.Title ?? "")} <span class="count">{group.Count()}</span></summary>
                """);
            if (RuleDocs.Example(group.Key) is { } example)
                Add($"<pre><code>{E(example)}</code></pre>");
            Add($"""<p><a href="{E(HelpLinks.For(group.Key))}">Documentation</a></p><div class="scroll"><table><thead><tr><th>Severity</th><th>Location</th><th>Message</th><th>Fix</th></tr></thead><tbody>""");
            foreach (var f in group)
                Add($"""<tr class="finding"><td>{Badge(f.Severity)}</td><td><code>{E(f.File)}:{f.Line}</code></td><td>{E(f.Message)}</td><td>{(f.Fixable ? "automatic" : "manual")}</td></tr>""");
            Add("</tbody></table></div></details>");
        }

        Add("</section>");
    }

    private static string Badge(ReportSeverity severity)
    {
        var (icon, name) = severity switch
        {
            ReportSeverity.Error => ("✕", "error"),
            ReportSeverity.Warning => ("▲", "warning"),
            ReportSeverity.Suggestion => ("●", "suggestion"),
            _ => ("○", "info"),
        };
        return $"""<span class="badge {name}"><i aria-hidden="true">{icon}</i> {name}</span>""";
    }

    private static string Meter(double value) =>
        $"""<span class="meter" role="img" aria-label="Score {N(value)} of 100"><span style="width:{N(value)}%"></span></span>""";

    private static string N(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    private static string E(string text) => WebUtility.HtmlEncode(text);

    private void Add(string html) => _html.Append(html.ReplaceLineEndings("\n")).Append('\n');

    private static string Resource(string name)
    {
        using var reader = new StreamReader(typeof(HtmlReportWriter).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }
}
