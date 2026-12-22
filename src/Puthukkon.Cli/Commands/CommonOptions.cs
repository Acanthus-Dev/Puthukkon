using System.CommandLine;
using System.CommandLine.Parsing;
using Puthukkon.Cli.Analysis;
using Puthukkon.Cli.Configuration;
using Puthukkon.Cli.Model;
using Puthukkon.Core;

namespace Puthukkon.Cli.Commands;

/// <summary>Options shared by the commands that load a solution, and their merge with <c>puthukkon.json</c>.</summary>
internal sealed class CommonOptions
{
    public Argument<string> Path { get; } = new("path")
    {
        Description = "A .sln, .slnx or .csproj file, or a folder.",
        DefaultValueFactory = _ => ".",
    };

    public Option<string[]> Rules { get; } = new("--rules") { Description = "Rule IDs or categories, comma separated, e.g. PTK001,async." };

    public Option<string[]> ExcludeRules { get; } = new("--exclude-rules") { Description = "Rule IDs or categories to leave out." };

    public Option<string?> Mode { get; } = Choice("--mode", "How willing Puthukkon is to change behaviour.", "conservative", "standard", "aggressive");

    public Option<string?> Project { get; } = new("--project") { Description = "Glob on project names or paths." };

    public Option<string[]> Exclude { get; } = new("--exclude") { Description = "Glob of files or folders to leave out. Repeatable." };

    public Option<string?> Configuration { get; } = new("--configuration") { Description = "MSBuild configuration, e.g. Release." };

    public Option<string?> Framework { get; } = new("--framework") { Description = "Only load this target framework, e.g. net8.0." };

    public Option<bool> Verbose { get; } = new("--verbose") { Description = "Show all messages from MSBuild while loading." };

    public void AddTo(Command command)
    {
        command.Add(Path);
        foreach (var option in new Option[] { Rules, ExcludeRules, Mode, Project, Exclude, Configuration, Framework, Verbose })
            command.Add(option);
    }

    public static Option<string?> Choice(string name, string description, params string[] values)
    {
        var option = new Option<string?>(name) { Description = $"{description} One of: {string.Join(", ", values)}." };
        option.AcceptOnlyFromAmong(values);
        return option;
    }

    public ScanTarget Target(CliHost host, ParseResult parse) => ScanTarget.Resolve(host.FullPath(parse.GetValue(Path)!));

    public ScanSettings Settings(ParseResult parse, ConfigFile config)
    {
        var mode = parse.GetValue(Mode) ?? Check(config.Mode, "mode", "conservative", "standard", "aggressive");
        var options = config.Options.ToDictionary(o => "puthukkon." + o.Key, o => o.Value);
        if (mode is not null)
            options[PuthukkonOptions.ModeKey] = mode;

        var include = RuleSelection.Split(parse.GetValue(Rules));
        var project = parse.GetValue(Project) ?? config.Project;
        return new ScanSettings(
            RuleSelection.Select(include.Count > 0 ? include : config.Rules, [.. RuleSelection.Split(parse.GetValue(ExcludeRules)), .. config.ExcludeRules]),
            options,
            project is null ? [] : [new Glob(project)],
            Glob.All([.. RuleSelection.Split(parse.GetValue(Exclude)), .. config.Exclude]));
    }

    public Task<LoadedSolution> LoadAsync(CliHost host, ParseResult parse, ScanTarget target, CancellationToken cancellationToken) =>
        Workspaces.LoadAsync(host, target, parse.GetValue(Configuration), parse.GetValue(Framework), parse.GetValue(Verbose), cancellationToken);

    /// <summary>Validates a value from <c>puthukkon.json</c>.</summary>
    public static string? Check(string? value, string key, params string[] allowed) =>
        value is null || allowed.Contains(value)
            ? value
            : throw CliException.Invalid($"{ConfigFile.FileName}: \"{key}\" must be one of {string.Join(", ", allowed)}.");

    public static ReportSeverity ParseSeverity(string? value) => value switch
    {
        "info" => ReportSeverity.Info,
        "warning" => ReportSeverity.Warning,
        _ => ReportSeverity.Suggestion,
    };
}
