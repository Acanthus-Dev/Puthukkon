using System.CommandLine;
using Puthukkon.Cli.Model;
using Puthukkon.Cli.Reports;

namespace Puthukkon.Cli.Commands;

/// <summary><c>--report</c>, <c>--output</c> and <c>--compare</c>.</summary>
internal sealed class OutputOptions
{
    private readonly Option<string[]> _formats = new("--report") { Description = $"Report format, repeatable: {string.Join(", ", ReportWriters.Formats)}." };
    private readonly Option<string> _folder = new("--output") { Description = "Folder for report files.", DefaultValueFactory = _ => "puthukkon-report" };
    private readonly Option<string?> _compare = CompareOption();

    public static Option<string?> CompareOption() => new("--compare") { Description = "Earlier JSON report: shows new and fixed findings and the score trend." };

    public void AddTo(Command command)
    {
        _formats.Validators.Add(result =>
        {
            foreach (var token in result.Tokens.SelectMany(t => t.Value.Split(',')).Where(f => !ReportWriters.Formats.Contains(f)))
                result.AddError($"Unknown report format '{token}'. Use {string.Join(", ", ReportWriters.Formats)}.");
        });
        command.Add(_formats);
        command.Add(_folder);
        command.Add(_compare);
    }

    public Report? Previous(CliHost host, ParseResult parse) =>
        parse.GetValue(_compare) is { } path ? Report.Load(host.FullPath(path)) : null;

    public void Write(CliHost host, ParseResult parse, Report report)
    {
        var formats = Configuration.RuleSelection.Split(parse.GetValue(_formats)).Distinct().ToList();
        if (formats.Count == 0 || formats.Remove("console"))
            ConsoleReport.Write(host.Console, report);

        if (formats.Count == 0)
            return;

        var folder = host.FullPath(parse.GetValue(_folder)!);
        Directory.CreateDirectory(folder);
        foreach (var writer in formats.Select(ReportWriters.For))
        {
            var path = Path.Combine(folder, writer.FileName);
            File.WriteAllText(path, writer.Render(report));
            host.Out.WriteLine($"Wrote {path}");
        }
    }
}
