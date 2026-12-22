using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Table;

/// <summary>One condition a match must meet; false rejects it.</summary>
/// <typeparam name="T">The kind of operation it looks at. A check on <see cref="IOperation"/> works for every rule.</typeparam>
public delegate bool Check<in T>(T operation, RuleContext context)
    where T : IOperation;

/// <summary>What a check can see besides the operation.</summary>
public readonly struct RuleContext
{
    internal RuleContext(
        CompilationCapabilities capabilities, ISymbol containingSymbol, INamedTypeSymbol? requiredType, AnalyzerOptions options, IMethodSymbol? entryPoint)
    {
        Capabilities = capabilities;
        ContainingSymbol = containingSymbol;
        RequiredType = requiredType;
        Options = options;
        EntryPoint = entryPoint;
    }

    /// <summary>What the analyzed project has.</summary>
    public CompilationCapabilities Capabilities { get; }

    /// <summary>The method, property or field the operation is in.</summary>
    public ISymbol ContainingSymbol { get; }

    /// <summary>The type named in <see cref="OperationRule{T}.Requires"/>, looked up in this compilation.</summary>
    public INamedTypeSymbol? RequiredType { get; }

    /// <summary>The analyzer options, e.g. for <see cref="PuthukkonOptions.For(AnalyzerOptions, SyntaxTree)"/>.</summary>
    public AnalyzerOptions Options { get; }

    /// <summary>The program's entry point (<c>Main</c> or top-level statements), or null for a library.</summary>
    public IMethodSymbol? EntryPoint { get; }
}

/// <summary>A rule run by <see cref="TableRulesAnalyzer"/> instead of its own class.</summary>
public abstract class TableRule
{
    private protected TableRule(DiagnosticDescriptor descriptor) => Descriptor = descriptor;

    /// <summary>The rule.</summary>
    public DiagnosticDescriptor Descriptor { get; }

    /// <summary>Resolves symbols and registers actions. Registering nothing keeps the rule silent for this project.</summary>
    internal abstract void Register(CompilationStartAnalysisContext context, CompilationCapabilities capabilities);
}

/// <summary>Tier 1: reports every use of the APIs listed in <c>rules.json</c>. Message arguments: the API, an empty suffix.</summary>
internal sealed class UsageRule(DiagnosticDescriptor descriptor, ImmutableArray<Usage> usages) : TableRule(descriptor)
{
    internal override void Register(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var known = UsageMatcher.Resolve(usages, capabilities, skipObsolete: false);
        if (known.IsEmpty)
            return;

        UsageMatcher.Register(
            context,
            known,
            skipObsolete: false,
            (_, _) => true,
            _ => true,
            (location, api) => Diagnostic.Create(Descriptor, location, api, Suffix.None));
    }
}

/// <summary>
/// Tier 2: one kind of operation and a chain of checks. Declared in <see cref="CheckRules"/>; checks run in the order
/// they are added, so put cheap ones first.
/// </summary>
/// <typeparam name="T">The operation the rule starts from.</typeparam>
public sealed class OperationRule<T> : TableRule
    where T : class, IOperation
{
    private readonly OperationKind[] _kinds;
    private readonly List<Check<T>> _checks = [];
    private string? _requires;
    private Func<T, RuleContext, object[]> _arguments = (operation, _) => [operation.Syntax.ToString()];
    private Func<T, Location> _location = operation => operation.Syntax.GetLocation();

    internal OperationRule(DiagnosticDescriptor descriptor, OperationKind[] kinds)
        : base(descriptor) => _kinds = kinds;

    /// <summary>The rule stays silent in projects without this type (golden rule 3).</summary>
    /// <param name="metadataName">Metadata name, e.g. <c>System.Net.Http.HttpClient</c>.</param>
    public OperationRule<T> Requires(string metadataName)
    {
        _requires = metadataName;
        return this;
    }

    /// <summary>Adds a condition.</summary>
    public OperationRule<T> Where(Check<T> check)
    {
        _checks.Add(check);
        return this;
    }

    /// <summary>The message arguments; by default the code that was found.</summary>
    public OperationRule<T> Report(Func<T, object[]> arguments)
    {
        _arguments = (operation, _) => arguments(operation);
        return this;
    }

    /// <summary>The message arguments, when they depend on the project or its options.</summary>
    public OperationRule<T> Report(Func<T, RuleContext, object[]> arguments)
    {
        _arguments = arguments;
        return this;
    }

    /// <summary>Where to report; by default the whole operation. See <see cref="Locations"/>.</summary>
    public OperationRule<T> At(Func<T, Location> location)
    {
        _location = location;
        return this;
    }

    internal override void Register(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        INamedTypeSymbol? required = null;
        if (_requires is not null && (required = capabilities.GetType(_requires)) is null)
            return;

        var checks = _checks.ToArray();
        var arguments = _arguments;
        var location = _location;
        var entryPoint = context.Compilation.GetEntryPoint(context.CancellationToken);
        context.RegisterOperationAction(
            c =>
            {
                if (c.Operation is not T operation)
                    return;

                var rule = new RuleContext(capabilities, c.ContainingSymbol, required, c.Options, entryPoint);
                foreach (var check in checks)
                {
                    if (!check(operation, rule))
                        return;
                }

                c.ReportDiagnostic(Diagnostic.Create(Descriptor, location(operation), arguments(operation, rule)));
            },
            _kinds);
    }
}

/// <summary>Starts the declaration of a Tier 2 rule.</summary>
public static class Rule
{
    /// <summary>A rule that starts from operations of type <typeparamref name="T"/>.</summary>
    /// <param name="descriptor">The rule.</param>
    /// <param name="kinds">The operation kinds Roslyn should call it for.</param>
    public static OperationRule<T> On<T>(DiagnosticDescriptor descriptor, params OperationKind[] kinds)
        where T : class, IOperation => new(descriptor, kinds);
}
