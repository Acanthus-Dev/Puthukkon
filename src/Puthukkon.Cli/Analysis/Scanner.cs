using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Puthukkon.Cli.Model;
using Puthukkon.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.Cli.Analysis;

/// <summary>What to scan; the result of merging command line, <c>puthukkon.json</c> and defaults.</summary>
internal sealed record ScanSettings(
    IReadOnlyList<RuleMetadata> Rules,
    IReadOnlyDictionary<string, string> Options,
    IReadOnlyList<Glob> Projects,
    IReadOnlyList<Glob> Exclude)
{
    public string Mode => Options.GetValueOrDefault(PuthukkonOptions.ModeKey, "from project");

    public bool Includes(Project project, LoadedSolution solution) =>
        Projects.Count == 0
        || Projects.Any(g => g.IsMatch(System.IO.Path.GetFileNameWithoutExtension(project.FilePath!)) || g.IsMatch(solution.Relative(project.FilePath!)));

    public bool Includes(string relativePath) => !Exclude.Any(g => g.IsMatch(relativePath));
}

/// <summary>Runs the rules on every project and turns diagnostics into findings.</summary>
internal static class Scanner
{
    public static async Task<IReadOnlyList<ProjectReport>> ScanAsync(LoadedSolution loaded, ScanSettings settings, CancellationToken cancellationToken)
    {
        var reports = new List<ProjectReport>();

        // A multi-targeted project is loaded once per framework but reported once.
        var projects = loaded.Projects.Where(p => settings.Includes(p, loaded)).GroupBy(p => p.FilePath!).ToList();
        var owners = projects
            .SelectMany(p => p.SelectMany(f => f.Documents).Select(d => (Project: p.Key, File: d.FilePath)))
            .Where(d => d.File is not null)
            .GroupBy(d => d.File!, d => d.Project)
            .ToDictionary(g => g.Key, g => Owner(g.Key, g));
        foreach (var flavours in projects)
            reports.Add(await ScanProjectAsync(loaded, settings, [.. flavours], owners, cancellationToken));

        return [.. reports.OrderBy(r => r.Path, StringComparer.Ordinal)];
    }

    /// <summary>A linked file counts once: for the project it lies in, else for the first one that links it.</summary>
    private static string Owner(string file, IEnumerable<string> projects) =>
        projects
            .Distinct()
            .OrderByDescending(p => file.StartsWith(System.IO.Path.GetDirectoryName(p)! + System.IO.Path.DirectorySeparatorChar, StringComparison.Ordinal) ? p.Length : 0)
            .ThenBy(p => p, StringComparer.Ordinal)
            .First();

    private static async Task<ProjectReport> ScanProjectAsync(
        LoadedSolution loaded,
        ScanSettings settings,
        IReadOnlyList<Project> flavours,
        IReadOnlyDictionary<string, string> owners,
        CancellationToken cancellationToken)
    {
        var perFlavour = new List<(HashSet<string> Files, Dictionary<(string, string, TextSpan), Finding> Findings)>();
        var lines = new Dictionary<string, int>();
        foreach (var project in flavours)
        {
            var files = new HashSet<string>();
            foreach (var document in project.Documents.Where(d => IsUserCode(loaded, settings, d) && owners[d.FilePath!] == project.FilePath))
            {
                var file = loaded.Relative(document.FilePath!);
                files.Add(file);
                if (!lines.ContainsKey(file))
                    lines[file] = (await document.GetTextAsync(cancellationToken)).Lines.Count(l => !string.IsNullOrWhiteSpace(l.ToString()));
            }

            var findings = new Dictionary<(string, string, TextSpan), Finding>();
            foreach (var diagnostic in await RuleEngine.AnalyzeAsync(project, settings.Rules, settings.Options, cancellationToken))
            {
                var finding = await ToFindingAsync(loaded, diagnostic, cancellationToken);
                if (files.Contains(finding.File))
                    findings.TryAdd((finding.RuleId, finding.File, diagnostic.Location.SourceSpan), finding);
            }

            perFlavour.Add((files, findings));
        }

        var merged = perFlavour
            .SelectMany(f => f.Findings)
            .GroupBy(f => f.Key)
            .Select(g => g.First().Value with
            {
                // A fix is only safe when every framework that compiles the file agrees.
                Fixable = perFlavour
                    .Where(f => f.Files.Contains(g.Key.Item2))
                    .All(f => f.Findings.TryGetValue(g.Key, out var same) && same.Fixable),
            })
            .OrderBy(f => f.File, StringComparer.Ordinal)
            .ThenBy(f => f.Line)
            .ThenBy(f => f.Column)
            .ThenBy(f => f.RuleId, StringComparer.Ordinal)
            .ToList();

        return new ProjectReport(
            System.IO.Path.GetFileNameWithoutExtension(flavours[0].FilePath!),
            loaded.Relative(flavours[0].FilePath!),
            [.. flavours.Select(Framework).OfType<string>().Order(StringComparer.Ordinal)],
            Scoring.Calculate(lines.Values.Sum(), merged.Select(f => (f.RuleId, f.Severity))),
            merged);
    }

    /// <summary>Hand-written code inside the scan: not generated, not below <c>obj</c>, not excluded.</summary>
    public static bool IsUserCode(LoadedSolution loaded, ScanSettings settings, Document document)
    {
        if (document.FilePath is not { } path || document is SourceGeneratedDocument)
            return false;

        var relative = loaded.Relative(path);
        return !relative.Split('/').Contains("obj")
            && !relative.EndsWith(".g.cs", StringComparison.OrdinalIgnoreCase)
            && !relative.EndsWith(".g.i.cs", StringComparison.OrdinalIgnoreCase)
            && !relative.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase)
            && !relative.EndsWith(".generated.cs", StringComparison.OrdinalIgnoreCase)
            && settings.Includes(relative);
    }

    private static async Task<Finding> ToFindingAsync(LoadedSolution loaded, Diagnostic diagnostic, CancellationToken cancellationToken)
    {
        var tree = diagnostic.Location.SourceTree!;
        var span = diagnostic.Location.GetLineSpan().Span;
        var file = loaded.Relative(tree.FilePath);
        var code = (await tree.GetTextAsync(cancellationToken)).ToString(diagnostic.Location.SourceSpan);
        return new Finding(
            diagnostic.Id,
            SeverityOf(diagnostic),
            file,
            span.Start.Line + 1,
            span.Start.Character + 1,
            span.End.Line + 1,
            span.End.Character + 1,
            diagnostic.GetMessage(System.Globalization.CultureInfo.InvariantCulture),
            PuthukkonCodeFixProvider.IsFixable(diagnostic),
            BaselineFile.Fingerprint(diagnostic.Id, file, diagnostic.Properties.ContainsKey(DiagnosticProperties.Sensitive) ? "" : code),
            diagnostic.Properties.GetValueOrDefault(DiagnosticProperties.Key));
    }

    private static ReportSeverity SeverityOf(Diagnostic diagnostic) => diagnostic.Severity switch
    {
        DiagnosticSeverity.Error => ReportSeverity.Error,
        DiagnosticSeverity.Warning => ReportSeverity.Warning,
        _ when diagnostic.Properties.ContainsKey(DiagnosticProperties.Informational) => ReportSeverity.Info,

        // Roslyn has one level for both, so an info rule stays info and everything else is a suggestion.
        _ => RuleCatalog.Find(diagnostic.Id)?.Severity == RuleSeverity.Info ? ReportSeverity.Info : ReportSeverity.Suggestion,
    };

    /// <summary>"App(net8.0)" is how Roslyn names the flavours of a multi-targeted project.</summary>
    private static string? Framework(Project project)
    {
        var open = project.Name.LastIndexOf('(');
        return open > 0 && project.Name.EndsWith(')') ? project.Name[(open + 1)..^1] : null;
    }
}
