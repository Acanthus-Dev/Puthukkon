using System.CommandLine;
using Puthukkon.Cli.Analysis;
using Puthukkon.Cli.Configuration;
using Puthukkon.Cli.Model;
using Puthukkon.Cli.Reports;

namespace Puthukkon.Cli.Commands;

/// <summary><c>scan</c>, <c>score</c> and <c>baseline</c>: load, analyze, then show the result in different ways.</summary>
internal static class ScanCommand
{
    private static readonly string[] Severities = ["info", "suggestion", "warning"];
    private static readonly string[] Gates = ["none", "new", "any"];

    public static Command Create(CliHost host)
    {
        var common = new CommonOptions();
        var severity = CommonOptions.Choice("--severity", "Minimum severity to report; default suggestion.", Severities);
        var output = new OutputOptions();
        var failOn = CommonOptions.Choice("--fail-on", "Exit with code 1 when there are findings.", Gates);
        var baseline = new Option<string?>("--baseline") { Description = "Ignore the findings in this baseline file." };
        var command = new Command("scan", "Analyze a solution, project or folder and report findings.");
        common.AddTo(command);
        output.AddTo(command);
        command.Add(severity);
        command.Add(failOn);
        command.Add(baseline);

        command.SetAction(async (parse, ct) =>
        {
            var target = common.Target(host, parse);
            var config = ConfigFile.Find(target.Root);
            var gate = parse.GetValue(failOn) ?? CommonOptions.Check(config.FailOn, "failOn", Gates) ?? "none";
            var baselinePath = parse.GetValue(baseline) is { } given ? host.FullPath(given)
                : config.Baseline is { } configured ? Path.GetFullPath(configured, config.Directory!)
                : null;
            var previous = output.Previous(host, parse);
            if (gate == "new" && baselinePath is null && previous is null)
                throw CliException.Invalid("--fail-on new needs --baseline or --compare to know what is new.");

            var known = baselinePath is null ? null : BaselineFile.Load(baselinePath);
            var minimum = CommonOptions.ParseSeverity(parse.GetValue(severity) ?? CommonOptions.Check(config.Severity, "severity", Severities));
            var report = await RunAsync(host, common, parse, target, config, minimum, known, ct);
            if (previous is not null)
                report = ReportBuilder.Compare(report, previous);

            output.Write(host, parse, report);

            // With a baseline the known findings are already gone; otherwise the previous report decides what is new.
            var offending = gate switch
            {
                "any" => report.Findings.Count(),
                "new" when known is not null => report.Findings.Count(),
                "new" => report.Comparison!.New,
                _ => 0,
            };
            if (offending == 0)
                return ExitCodes.Success;

            host.Error.WriteLine($"Gate failed: {offending} {(gate == "new" ? "new " : "")}finding(s).");
            return ExitCodes.GateFailed;
        });
        return command;
    }

    public static Command CreateScore(CliHost host)
    {
        var common = new CommonOptions();
        var compare = OutputOptions.CompareOption();
        var command = new Command("score", "Print the modernization score per project and for the solution.");
        common.AddTo(command);
        command.Add(compare);
        command.SetAction(async (parse, ct) =>
        {
            var target = common.Target(host, parse);
            var previous = parse.GetValue(compare) is { } path ? Report.Load(host.FullPath(path)) : null;
            var report = await RunAsync(host, common, parse, target, ConfigFile.Find(target.Root), ReportSeverity.Info, null, ct);
            ConsoleReport.WriteScore(host.Console, previous is null ? report : ReportBuilder.Compare(report, previous));
            return ExitCodes.Success;
        });
        return command;
    }

    public static Command CreateBaseline(CliHost host)
    {
        var common = new CommonOptions();
        var output = new Option<string?>("--output") { Description = $"File to write; default {BaselineFile.DefaultName} next to the solution." };
        var command = new Command("baseline", "Record the current findings so that only new ones fail the CI gate.");
        common.AddTo(command);
        command.Add(output);
        command.SetAction(async (parse, ct) =>
        {
            var target = common.Target(host, parse);
            var report = await RunAsync(host, common, parse, target, ConfigFile.Find(target.Root), ReportSeverity.Info, null, ct);
            var path = parse.GetValue(output) is { } given ? host.FullPath(given) : Path.Combine(target.Root, BaselineFile.DefaultName);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            BaselineFile.From(report.Findings).Save(path);
            host.Out.WriteLine($"Wrote {report.Findings.Count()} finding(s) to {path}");
            return ExitCodes.Success;
        });
        return command;
    }

    private static async Task<Report> RunAsync(
        CliHost host, CommonOptions common, ParseResult parse, ScanTarget target, ConfigFile config, ReportSeverity minimum, BaselineFile? baseline, CancellationToken cancellationToken)
    {
        var settings = common.Settings(parse, config);
        using var loaded = await common.LoadAsync(host, parse, target, cancellationToken);
        var projects = await Scanner.ScanAsync(loaded, settings, cancellationToken);
        if (projects.Count == 0)
            throw CliException.Invalid("No project matches --project.");

        return ReportBuilder.Build(host.Version, host.Time.GetUtcNow(), target.Name, settings.Mode, projects, minimum, baseline);
    }
}
