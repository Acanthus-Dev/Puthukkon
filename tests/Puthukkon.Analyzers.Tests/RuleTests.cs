using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Testing;

namespace Puthukkon.Analyzers.Tests;

/// <summary>Tests every rule gets for free from one positive sample: silent in generated code and when disabled.</summary>
public abstract class RuleTests<TAnalyzer, TFix>
    where TAnalyzer : DiagnosticAnalyzer, new()
    where TFix : CodeFixProvider, new()
{
    /// <summary>Source with at least one marked finding.</summary>
    protected abstract string Positive { get; }

    /// <summary>Options <see cref="Positive"/> needs.</summary>
    protected virtual TestOptions Options => new();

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
        return Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(Positive, Options);
    }

    [Fact]
    public Task Generated_code_is_not_flagged() =>
        Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(Clean, Options with { FileName = "/0/Test0.g.cs" });

    [Fact]
    public Task Severity_none_disables_the_rule() =>
        Verify<TAnalyzer, EmptyCodeFixProvider>.Diagnostics(
            Clean,
            Options with { Config = [.. Options.Config, $"dotnet_diagnostic.{new TAnalyzer().SupportedDiagnostics[0].Id}.severity = none"] });

    protected static Task Check(string source, TestOptions? options = null) => Verify<TAnalyzer, TFix>.Diagnostics(source, options);

    protected static Task Fix(string before, string after, TestOptions? options = null) => Verify<TAnalyzer, TFix>.Fix(before, after, options);

    protected static TestOptions Aggressive { get; } = new() { Config = ["puthukkon.mode = aggressive"] };

    protected static TestOptions Conservative { get; } = new() { Config = ["puthukkon.mode = conservative"] };
}

/// <summary>Base class for hint-only rules.</summary>
public abstract class HintTests<TAnalyzer> : RuleTests<TAnalyzer, EmptyCodeFixProvider>
    where TAnalyzer : DiagnosticAnalyzer, new();
