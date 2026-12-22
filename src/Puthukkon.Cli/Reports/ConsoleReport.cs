using System.Globalization;
using Puthukkon.Cli.Model;
using Puthukkon.Core;
using Spectre.Console;

namespace Puthukkon.Cli.Reports;

/// <summary>Human-readable output, grouped by rule and then file.</summary>
internal static class ConsoleReport
{
    public static void Write(IAnsiConsole console, Report report)
    {
        foreach (var rule in report.Findings.GroupBy(f => f.RuleId).OrderBy(g => g.Key, StringComparer.Ordinal))
        {
            var title = RuleCatalog.Find(rule.Key)?.Title ?? "";
            Line(console, $"[bold]{rule.Key}[/] {Markup.Escape(title)} [grey]({rule.Count()})[/]");
            foreach (var file in rule.GroupBy(f => f.File).OrderBy(g => g.Key, StringComparer.Ordinal))
            {
                Line(console, $"  [underline]{Markup.Escape(file.Key)}[/]");
                foreach (var finding in file)
                {
                    var color = Color(finding.Severity);
                    var fix = finding.Fixable ? " [green][[fix]][/]" : "";
                    Line(console, $"    {finding.Line}:{finding.Column} [{color}]{finding.Severity.ToString().ToLowerInvariant()}[/] {Markup.Escape(finding.Message)}{fix}");
                }
            }

            console.WriteLine();
        }

        WriteKeys(console, report);
        WriteSummary(console, report);
        WriteScore(console, report);
    }

    /// <summary>Scores per project and for the solution.</summary>
    public static void WriteScore(IAnsiConsole console, Report report)
    {
        var table = new Table().Border(TableBorder.Simple)
            .AddColumn("Project")
            .AddColumn(new TableColumn("Score").RightAligned())
            .AddColumn(new TableColumn("Lines").RightAligned())
            .AddColumn("Weakest category");
        foreach (var project in report.Projects)
            AddRow(table, Markup.Escape(project.Name), project.Score);

        AddRow(table, "[bold]Total[/]", report.Score);
        console.Write(table);
        if (report.Comparison is { } comparison)
            Line(console, $"Score {Number(comparison.PreviousScore)} → {Number(report.Score.Value)} ({Signed(comparison.ScoreChange)}) since {comparison.PreviousTimestamp.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
    }

    private static void WriteSummary(IAnsiConsole console, Report report)
    {
        var findings = report.Findings.ToList();
        var files = findings.Select(f => f.File).Distinct().Count();
        Line(console, findings.Count == 0
            ? "[green]No findings.[/]"
            : $"[bold]{Count(findings.Count, "finding")}[/] in {Count(files, "file")}, {findings.Count(f => f.Fixable)} with an automatic fix.");
        if (report.Suppressed > 0)
            Line(console, $"{Count(report.Suppressed, "finding")} ignored because of the baseline.");
        if (report.Comparison is { } comparison)
            Line(console, $"{comparison.New} new, {comparison.Fixed} fixed, {comparison.Remaining} remaining since the previous report.");
    }

    /// <summary>Configuration keys per project: the start of an options class for PTK030.</summary>
    private static void WriteKeys(IAnsiConsole console, Report report)
    {
        foreach (var project in report.Projects)
        {
            var keys = project.Findings.Where(f => f.Key is not null).Select(f => f.Key!).Distinct().Order(StringComparer.Ordinal).ToList();
            if (keys.Count > 0)
                Line(console, $"Configuration keys read by {Markup.Escape(project.Name)}: {Markup.Escape(string.Join(", ", keys))}");
        }
    }

    private static void AddRow(Table table, string name, Score score)
    {
        var weakest = score.Categories.OrderBy(c => c.Value).ThenBy(c => c.Key, StringComparer.Ordinal).Select(c => $"{c.Key} ({Number(c.Value)})").FirstOrDefault() ?? "–";
        table.AddRow(name, Number(score.Value), score.Lines.ToString(CultureInfo.InvariantCulture), weakest);
    }

    private static void Line(IAnsiConsole console, string markup) => console.MarkupLine(markup);

    private static string Count(int count, string noun) => $"{count} {noun}{(count == 1 ? "" : "s")}";

    private static string Number(double value) => value.ToString("0.0", CultureInfo.InvariantCulture);

    private static string Signed(double value) => value.ToString("+0.0;-0.0;±0.0", CultureInfo.InvariantCulture);

    private static string Color(ReportSeverity severity) => severity switch
    {
        ReportSeverity.Error => "red",
        ReportSeverity.Warning => "yellow",
        ReportSeverity.Suggestion => "blue",
        _ => "grey",
    };
}
