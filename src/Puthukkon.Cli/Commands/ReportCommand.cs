using System.CommandLine;
using System.Text.Json;
using Puthukkon.Cli.Model;
using Puthukkon.Core;
using Spectre.Console;

namespace Puthukkon.Cli.Commands;

/// <summary>Commands that need no solution: <c>report</c> and <c>rules</c>.</summary>
internal static class ReportCommand
{
    public static Command Create(CliHost host)
    {
        var json = new Argument<string>("json") { Description = $"A {Report.FileName} written by 'puthukkon scan --report json'." };
        var output = new OutputOptions();
        var command = new Command("report", "Render an existing JSON report as HTML, SARIF or console output.") { json };
        output.AddTo(command);
        command.SetAction(parse =>
        {
            var report = Report.Load(host.FullPath(parse.GetValue(json)!));
            if (output.Previous(host, parse) is { } previous)
                report = ReportBuilder.Compare(report, previous);

            output.Write(host, parse, report);
            return ExitCodes.Success;
        });
        return command;
    }

    public static Command CreateRules(CliHost host)
    {
        var format = CommonOptions.Choice("--format", "Output format; default table.", "table", "markdown", "json");
        var command = new Command("rules", "List all rules.") { format };
        command.SetAction(parse =>
        {
            switch (parse.GetValue(format))
            {
                case "markdown":
                    host.Out.WriteLine("| ID | Category | Title | Fix | Severity | Requires |");
                    host.Out.WriteLine("|---|---|---|---|---|---|");
                    foreach (var rule in RuleCatalog.All)
                        host.Out.WriteLine($"| [{rule.Id}](rules/{rule.Id}.md) | {rule.Category} | {rule.Title.Replace("|", "\\|")} | {FixText(rule)} | {rule.Severity} | {rule.Requires} |");
                    break;

                case "json":
                    host.Out.WriteLine(JsonSerializer.Serialize(
                        RuleCatalog.All.Select(r => new { r.Id, r.Category, r.Title, Severity = r.Severity.ToString(), Fix = r.Fix.ToString(), r.Requires, r.HelpLink }), Report.Json));
                    break;

                default:
                    var table = new Table().Border(TableBorder.Simple).AddColumns("ID", "Category", "Title", "Fix", "Severity");
                    foreach (var rule in RuleCatalog.All)
                        table.AddRow(rule.Id, rule.Category, Markup.Escape(rule.Title), FixText(rule), rule.Severity.ToString());
                    host.Console.Write(table);
                    break;
            }

            return ExitCodes.Success;
        });
        return command;
    }

    private static string FixText(RuleMetadata rule) => rule.Fix switch
    {
        FixKind.Automatic => "automatic",
        FixKind.BehaviourNote => "behaviour note",
        _ => "hint",
    };
}
