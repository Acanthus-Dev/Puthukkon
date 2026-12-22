using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Text;
using Puthukkon.Core;

namespace Puthukkon.Analyzers;

/// <summary>
/// Base class of the rules with their own class: one descriptor, concurrent execution, no generated code, capabilities
/// resolved once per compilation, and silent when <c>puthukkon.json</c> turns the rule off.
/// </summary>
public abstract class PuthukkonAnalyzer(DiagnosticDescriptor rule) : DiagnosticAnalyzer
{
    /// <summary>The rule this analyzer reports.</summary>
    protected DiagnosticDescriptor Rule { get; } = rule;

    /// <inheritdoc />
    public sealed override ImmutableArray<DiagnosticDescriptor> SupportedDiagnostics { get; } = ImmutableArray.Create(rule);

    /// <inheritdoc />
    public sealed override void Initialize(AnalysisContext context)
    {
        context.EnableConcurrentExecution();
        context.ConfigureGeneratedCodeAnalysis(GeneratedCodeAnalysisFlags.None);
        context.RegisterCompilationStartAction(start =>
        {
            if (RuleSwitches.For(start.Options, start.CancellationToken).IsEnabled(Rule.Id))
                Start(start, CompilationCapabilities.Create(start.Compilation));
        });
    }

    /// <summary>Resolves symbols and registers actions. Registering nothing keeps the rule silent for this project.</summary>
    protected abstract void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities);

    /// <summary>Creates a finding.</summary>
    /// <param name="location">Where to report.</param>
    /// <param name="fix">Fix variant, or null when only a hint is given.</param>
    /// <param name="args">Message arguments.</param>
    /// <param name="severity">Overrides the default severity, e.g. for the "add a package" variant.</param>
    /// <param name="properties">Additional data for the code fix or the CLI.</param>
    protected Diagnostic Finding(
        Location location,
        string? fix,
        object[] args,
        DiagnosticSeverity? severity = null,
        params (string Key, string? Value)[] properties)
    {
        var builder = ImmutableDictionary.CreateBuilder<string, string?>();
        if (fix is not null)
            builder.Add(DiagnosticProperties.Fix, fix);
        if (severity == DiagnosticSeverity.Info)
            builder.Add(DiagnosticProperties.Informational, null);
        foreach (var (key, value) in properties)
            builder.Add(key, value);

        return Diagnostic.Create(
            Rule,
            location,
            severity ?? Rule.DefaultSeverity,
            additionalLocations: (IEnumerable<Location>?)null,
            builder.ToImmutable(),
            args);
    }

    /// <summary>From <c>new</c> to the closing parenthesis, without a possibly long initializer.</summary>
    protected static Location CreationLocation(SyntaxNode creation) => CreationSpan(creation);

    /// <summary>From <c>new</c> to the closing parenthesis, without a possibly long initializer.</summary>
    internal static Location CreationSpan(SyntaxNode creation)
    {
        var end = creation switch
        {
            ObjectCreationExpressionSyntax o => o.ArgumentList?.Span.End ?? o.Type.Span.End,
            ImplicitObjectCreationExpressionSyntax i => i.ArgumentList.Span.End,
            _ => creation.Span.End,
        };
        return Location.Create(creation.SyntaxTree, TextSpan.FromBounds(creation.SpanStart, end));
    }
}

/// <summary>Message suffixes that explain why no fix is offered.</summary>
internal static class Suffix
{
    public const string None = "";
    public const string CustomMessage = " (no automatic fix: the custom exception message would be lost)";
    public const string BehaviourNote = " (no automatic fix in this mode: behaviour could change)";

    public static string AddPackage(string package) => $" (add package {package} to enable this)";

    public static string NoFix(string reason) => $" (no automatic fix: {reason})";
}
