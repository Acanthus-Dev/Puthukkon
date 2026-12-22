using System;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Table;

namespace Puthukkon.Analyzers.Tests;

/// <summary>
/// Tests every rule gets for free from one positive sample: silent in generated code, with severity none, and when
/// <c>puthukkon.json</c> excludes it.
/// </summary>
public abstract class RuleTests<TAnalyzer, TFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    /// <summary>Source with at least one marked finding.</summary>
    protected abstract string Positive { get; }

    /// <summary>Options <see cref="Positive"/> needs.</summary>
    protected virtual TestOptions Options => new();

    /// <summary>The rule under test. Analyzers that run several rules need it, so the other rules stay quiet.</summary>
    protected virtual string RuleId =>
        new TAnalyzer().SupportedDiagnostics is [var only]
            ? only.Id
            : throw new InvalidOperationException($"{typeof(TAnalyzer).Name} runs several rules: override {nameof(RuleId)}.");

    private string Clean
    {
        get
        {
            TestFileMarkupParser.GetSpans(Positive, out var source, out System.Collections.Immutable.ImmutableDictionary<string, System.Collections.Immutable.ImmutableArray<Microsoft.CodeAnalysis.Text.TextSpan>> _);
            return source;
        }
    }

    [Fact]
    public Task Positive_sample_is_reported()
    {
        Assert.Contains("{|PTK", Positive);
        return Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(Positive, Scoped(Options));
    }

    [Fact]
    public Task Generated_code_is_not_flagged() =>
        Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(Clean, Scoped(Options) with { FileName = "/0/Test0.g.cs" });

    [Fact]
    public Task Severity_none_disables_the_rule() =>
        Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(
            Clean,
            Scoped(Options) with { Config = [.. Options.Config, $"dotnet_diagnostic.{RuleId}.severity = none"] });

    [Fact]
    public Task Excluding_it_in_puthukkon_json_disables_the_rule() =>
        Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(
            Clean,
            Scoped(Options) with { PuthukkonJson = $$"""{ "excludeRules": ["{{RuleId}}"] }""" });

    protected Task Check(string source, TestOptions? options = null) => Verify<TAnalyzer, TFix>.Diagnostics(source, Scoped(options));

    protected Task Fix(string before, string after, TestOptions? options = null) => Verify<TAnalyzer, TFix>.Fix(before, after, Scoped(options));

    protected static TestOptions Aggressive { get; } = new() { Config = ["puthukkon.mode = aggressive"] };

    protected static TestOptions Conservative { get; } = new() { Config = ["puthukkon.mode = conservative"] };

    private TestOptions Scoped(TestOptions? options) => (options ?? new TestOptions()) with { Only = RuleId };
}

/// <summary>Base class for hint-only rules.</summary>
public abstract class HintTests<TAnalyzer> : RuleTests<TAnalyzer, EmptyCodeFixProvider>
    where TAnalyzer : DiagnosticAnalyzer, new();

/// <summary>
/// Base class for rules without their own class, run by <see cref="TableRulesAnalyzer"/>. The rule ID is taken from
/// the test class name: <c>PTK081Tests</c> tests PTK081.
/// </summary>
public abstract class TableRuleTests : HintTests<TableRulesAnalyzer>
{
    /// <inheritdoc />
    protected override string RuleId =>
        Regex.Match(GetType().Name, @"^PTK\d{3}") is { Success: true } match
            ? match.Value
            : throw new InvalidOperationException($"{GetType().Name}: name the class PTKnnnTests, or override {nameof(RuleId)}.");
}
