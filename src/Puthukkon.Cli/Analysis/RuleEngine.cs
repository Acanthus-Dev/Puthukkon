using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers;
using Puthukkon.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.Cli.Analysis;

/// <summary>
/// Runs the analyzers that ship with the CLI. The package referenced by the scanned project is ignored, so results only
/// depend on the CLI version.
/// </summary>
internal static class RuleEngine
{
    /// <summary>Every analyzer: one per rule with its own class, plus the table analyzer that runs the others.</summary>
    private static readonly ImmutableArray<DiagnosticAnalyzer> Analyzers =
        [.. Instances<DiagnosticAnalyzer>(typeof(PuthukkonAnalyzer).Assembly).OrderBy(a => a.GetType().Name, StringComparer.Ordinal)];

    private static readonly ImmutableDictionary<string, PuthukkonCodeFixProvider> Fixes =
        Instances<PuthukkonCodeFixProvider>(typeof(PuthukkonCodeFixProvider).Assembly).ToImmutableDictionary(f => f.RuleId);

    public static PuthukkonCodeFixProvider? FixFor(string ruleId) => Fixes.GetValueOrDefault(ruleId);

    public static async Task<ImmutableArray<Diagnostic>> AnalyzeAsync(
        Project project,
        IEnumerable<RuleMetadata> rules,
        IReadOnlyDictionary<string, string> options,
        CancellationToken cancellationToken)
    {
        var compilation = await project.GetCompilationAsync(cancellationToken)
            ?? throw CliException.Load($"{project.Name} cannot be compiled.");

        var ids = rules.Select(r => r.Id).ToHashSet();
        var crashes = new List<string>();
        var withAnalyzers = compilation.WithAnalyzers(
            [.. Analyzers.Where(a => a.SupportedDiagnostics.Any(d => ids.Contains(d.Id)))],
            new CompilationWithAnalyzersOptions(
                new AnalyzerOptions(
                    // The CLI has already merged puthukkon.json with the command line; the copy the package adds would undo --rules.
                    [.. project.AnalyzerOptions.AdditionalFiles.Where(f => !RuleSwitches.IsConfigFile(f.Path))],
                    new OverridingOptionsProvider(project.AnalyzerOptions.AnalyzerConfigOptionsProvider, options)),
                onAnalyzerException: (e, analyzer, _) =>
                {
                    lock (crashes)
                        crashes.Add($"{analyzer.GetType().Name}: {e.Message}");
                },
                concurrentAnalysis: true,
                logAnalyzerExecutionTime: false));

        var diagnostics = await withAnalyzers.GetAnalyzerDiagnosticsAsync(cancellationToken);
        if (crashes.Count > 0)
            throw new InvalidOperationException($"A rule failed in {project.Name}. {crashes.Order(StringComparer.Ordinal).First()}");

        return [.. diagnostics
            .Where(d => ids.Contains(d.Id) && d.Location.IsInSource && !d.IsSuppressed)
            .OrderBy(d => d.Location.SourceTree!.FilePath, StringComparer.Ordinal)
            .ThenBy(d => d.Location.SourceSpan.Start)
            .ThenBy(d => d.Id, StringComparer.Ordinal)];
    }

    private static IEnumerable<T> Instances<T>(System.Reflection.Assembly assembly) =>
        assembly
            .GetTypes()
            .Where(t => !t.IsAbstract && t.IsAssignableTo(typeof(T)))
            .Select(t => (T)Activator.CreateInstance(t)!);
}

/// <summary>Puts command line and <c>puthukkon.json</c> options on top of the project's own <c>.editorconfig</c>.</summary>
internal sealed class OverridingOptionsProvider(AnalyzerConfigOptionsProvider inner, IReadOnlyDictionary<string, string> overrides)
    : AnalyzerConfigOptionsProvider
{
    public override AnalyzerConfigOptions GlobalOptions => Wrap(inner.GlobalOptions);

    public override AnalyzerConfigOptions GetOptions(SyntaxTree tree) => Wrap(inner.GetOptions(tree));

    public override AnalyzerConfigOptions GetOptions(AdditionalText textFile) => Wrap(inner.GetOptions(textFile));

    private OverridingOptions Wrap(AnalyzerConfigOptions options) => new(options, overrides);

    private sealed class OverridingOptions(AnalyzerConfigOptions inner, IReadOnlyDictionary<string, string> overrides) : AnalyzerConfigOptions
    {
        public override IEnumerable<string> Keys => inner.Keys.Union(overrides.Keys);

        public override bool TryGetValue(string key, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out string? value) =>
            overrides.TryGetValue(key, out value) || inner.TryGetValue(key, out value);
    }
}
