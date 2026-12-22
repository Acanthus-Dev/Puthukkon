using System;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Table;

/// <summary>
/// Runs every rule that has no class of its own: the Tier 1 rules listed in <c>rules.json</c>
/// (<c>"implementation": "json"</c>) and the Tier 2 rules in <see cref="CheckRules"/> (<c>"implementation": "checks"</c>).
/// </summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class TableRulesAnalyzer : DiagnosticAnalyzer
{
    /// <summary>The rules this analyzer runs, ordered by ID.</summary>
    public static readonly ImmutableArray<TableRule> Rules = CreateRules();

    /// <inheritdoc />
    public override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = Rules.Select(r => r.Descriptor).ToImmutableArray();

    /// <inheritdoc />
    public override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(start =>
        {
            var switches = RuleSwitches.For(start.Options, start.CancellationToken);
            var suppressed = start.Compilation.Options.SpecificDiagnosticOptions;
            var capabilities = CompilationCapabilities.Create(start.Compilation);
            foreach (var rule in Rules)
            {
                var id = rule.Descriptor.Id;

                // Rules turned off cost nothing: in puthukkon.json, or with /nowarn and rule sets.
                if (switches.IsEnabled(id) && !(suppressed.TryGetValue(id, out var level) && level == ReportDiagnostic.Suppress))
                    rule.Register(start, capabilities);
            }
        });
    }

    private static ImmutableArray<TableRule> CreateRules()
    {
        var rules = ImmutableArray.CreateBuilder<TableRule>();
        foreach (var metadata in RuleCatalog.All.Where(r => r.Implementation == RuleImplementation.Json))
        {
            var descriptor = Descriptors.Find(metadata.Id)
                ?? throw new InvalidOperationException($"rules.json lists {metadata.Id}, but Descriptors.cs has no descriptor for it.");
            rules.Add(new UsageRule(descriptor, metadata.Usages));
        }

        rules.AddRange(CheckRules.All);
        return rules.OrderBy(r => r.Descriptor.Id, StringComparer.Ordinal).ToImmutableArray();
    }
}
