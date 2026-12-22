using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers.Data;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Table;

/// <summary>One condition a match must meet; false rejects it.</summary>
/// <typeparam name="T">
/// What it looks at: an operation or a symbol. A check on <see cref="IOperation"/> works for every operation rule.
/// </typeparam>
public delegate bool Check<in T>(T item, RuleContext context);

/// <summary>What the table rules share for one compilation: built once, before any rule registers.</summary>
public sealed class RuleSetup
{
    private readonly Lazy<EntityFramework?> _entityFramework;

    internal RuleSetup(Compilation compilation, CancellationToken cancellationToken)
    {
        Capabilities = CompilationCapabilities.Create(compilation);
        EntryPoint = compilation.GetEntryPoint(cancellationToken);
        _entityFramework = new Lazy<EntityFramework?>(() => EntityFramework.TryCreate(Capabilities), LazyThreadSafetyMode.ExecutionAndPublication);
    }

    /// <summary>What the analyzed project has.</summary>
    public CompilationCapabilities Capabilities { get; }

    /// <summary>The program's entry point (<c>Main</c> or top-level statements), or null for a library.</summary>
    public IMethodSymbol? EntryPoint { get; }

    /// <summary>Entity Framework 6 or Core, or null when the project uses neither.</summary>
    internal EntityFramework? EntityFramework => _entityFramework.Value;
}

/// <summary>What a check can see besides the operation or symbol.</summary>
public readonly struct RuleContext
{
    internal RuleContext(RuleSetup setup, ISymbol containingSymbol, INamedTypeSymbol? requiredType, AnalyzerOptions options)
    {
        Setup = setup;
        ContainingSymbol = containingSymbol;
        RequiredType = requiredType;
        Options = options;
    }

    /// <summary>What the analyzed project has.</summary>
    public CompilationCapabilities Capabilities => Setup.Capabilities;

    /// <summary>The method, property or field the operation is in; for a symbol rule, the symbol itself.</summary>
    public ISymbol ContainingSymbol { get; }

    /// <summary>The type named in <see cref="CheckRule{T}.Requires"/>, looked up in this compilation.</summary>
    public INamedTypeSymbol? RequiredType { get; }

    /// <summary>The analyzer options, e.g. for <see cref="PuthukkonOptions.For(AnalyzerOptions, SyntaxTree)"/>.</summary>
    public AnalyzerOptions Options { get; }

    /// <summary>The program's entry point (<c>Main</c> or top-level statements), or null for a library.</summary>
    public IMethodSymbol? EntryPoint => Setup.EntryPoint;

    /// <summary>Entity Framework, when the rule uses <see cref="CheckRule{T}.RequiresEntityFramework"/>.</summary>
    internal EntityFramework? EntityFramework => Setup.EntityFramework;

    private RuleSetup Setup { get; }
}

/// <summary>A rule run by <see cref="TableRulesAnalyzer"/> instead of its own class.</summary>
public abstract class TableRule
{
    private protected TableRule(DiagnosticDescriptor descriptor) => Descriptor = descriptor;

    /// <summary>The rule.</summary>
    public DiagnosticDescriptor Descriptor { get; }

    /// <summary>Resolves symbols and registers actions. Registering nothing keeps the rule silent for this project.</summary>
    internal abstract void Register(CompilationStartAnalysisContext context, RuleSetup setup);
}

/// <summary>
/// Tier 1 and 1b: reports every use of the APIs listed in <c>rules.json</c>, after the optional filters
/// <c>onlyIfTypeExists</c>, <c>skipObsolete</c> and <c>addPackage</c>. Message arguments: the API, the suffix.
/// </summary>
internal sealed class UsageRule(DiagnosticDescriptor descriptor, RuleMetadata metadata) : TableRule(descriptor)
{
    internal override void Register(CompilationStartAnalysisContext context, RuleSetup setup)
    {
        var capabilities = setup.Capabilities;
        if (metadata.OnlyIfTypeExists.Length > 0 && !capabilities.HasType(metadata.OnlyIfTypeExists))
            return;

        var known = UsageMatcher.Resolve(metadata.Usages, capabilities, metadata.SkipObsolete);
        if (known.IsEmpty)
            return;

        var note = metadata.AddPackage is { } package && !capabilities.HasType(package.UnlessTypeExists)
            ? Suffix.AddPackage(package.Package)
            : Suffix.None;
        UsageMatcher.Register(
            context,
            known,
            metadata.SkipObsolete,
            (_, _) => true,
            _ => true,
            (location, api) => Diagnostic.Create(Descriptor, location, api, note));
    }
}

/// <summary>
/// Tier 2: one starting point (an operation or a symbol) and a chain of checks. Declared in <see cref="CheckRules"/>;
/// checks run in the order they are added, so put cheap ones first.
/// </summary>
/// <typeparam name="T">The operation or symbol the rule starts from.</typeparam>
public sealed class CheckRule<T> : TableRule
    where T : class
{
    /// <summary>Registers the action: calls back with the item, its containing symbol, the options and the report method.</summary>
    internal delegate void Registrar(CompilationStartAnalysisContext context, Action<T, ISymbol, AnalyzerOptions, Action<Diagnostic>> analyze);

    private readonly Registrar _register;
    private readonly List<Check<T>> _checks = [];
    private readonly List<Func<RuleSetup, bool>> _conditions = [];
    private string? _requires;
    private Func<T, RuleContext, object[]> _arguments;
    private Func<T, Location> _location;

    internal CheckRule(DiagnosticDescriptor descriptor, Registrar register, Func<T, Location> location, Func<T, object[]> arguments)
        : base(descriptor)
    {
        _register = register;
        _location = location;
        _arguments = (item, _) => arguments(item);
    }

    /// <summary>The rule stays silent in projects without this type (golden rule 3).</summary>
    /// <param name="metadataName">Metadata name, e.g. <c>System.Net.Http.HttpClient</c>.</param>
    public CheckRule<T> Requires(string metadataName)
    {
        _requires = metadataName;
        return this;
    }

    /// <summary>The rule stays silent unless the project passes this test, e.g. has the replacement API.</summary>
    public CheckRule<T> OnlyIf(Func<CompilationCapabilities, bool> condition)
    {
        _conditions.Add(setup => condition(setup.Capabilities));
        return this;
    }

    /// <summary>The rule stays silent in projects without Entity Framework 6 or Core; checks in <see cref="Ef"/> need this.</summary>
    public CheckRule<T> RequiresEntityFramework()
    {
        _conditions.Add(setup => setup.EntityFramework is not null);
        return this;
    }

    /// <summary>Adds a condition.</summary>
    public CheckRule<T> Where(Check<T> check)
    {
        _checks.Add(check);
        return this;
    }

    /// <summary>The message arguments.</summary>
    public CheckRule<T> Report(Func<T, object[]> arguments)
    {
        _arguments = (item, _) => arguments(item);
        return this;
    }

    /// <summary>The message arguments, when they depend on the project or its options.</summary>
    public CheckRule<T> Report(Func<T, RuleContext, object[]> arguments)
    {
        _arguments = arguments;
        return this;
    }

    /// <summary>Where to report. See <see cref="Locations"/>.</summary>
    public CheckRule<T> At(Func<T, Location> location)
    {
        _location = location;
        return this;
    }

    internal override void Register(CompilationStartAnalysisContext context, RuleSetup setup)
    {
        INamedTypeSymbol? required = null;
        if (_requires is not null && (required = setup.Capabilities.GetType(_requires)) is null)
            return;

        foreach (var condition in _conditions)
        {
            if (!condition(setup))
                return;
        }

        var checks = _checks.ToArray();
        var arguments = _arguments;
        var location = _location;
        _register(context, (item, containing, options, report) =>
        {
            var rule = new RuleContext(setup, containing, required, options);
            foreach (var check in checks)
            {
                if (!check(item, rule))
                    return;
            }

            report(Diagnostic.Create(Descriptor, location(item), arguments(item, rule)));
        });
    }
}

/// <summary>Starts the declaration of a Tier 2 rule.</summary>
public static class Rule
{
    /// <summary>A rule that starts from operations of type <typeparamref name="T"/>. Reports the operation's code by default.</summary>
    /// <param name="descriptor">The rule.</param>
    /// <param name="kinds">The operation kinds Roslyn should call it for.</param>
    public static CheckRule<T> On<T>(DiagnosticDescriptor descriptor, params OperationKind[] kinds)
        where T : class, IOperation =>
        new(
            descriptor,
            (context, analyze) => context.RegisterOperationAction(
                c =>
                {
                    if (c.Operation is T operation)
                        analyze(operation, c.ContainingSymbol, c.Options, c.ReportDiagnostic);
                },
                kinds),
            operation => operation.Syntax.GetLocation(),
            operation => [operation.Syntax.ToString()]);

    /// <summary>A rule that starts from declared symbols of type <typeparamref name="T"/>. Reports the symbol's name at its declaration by default.</summary>
    /// <param name="descriptor">The rule.</param>
    /// <param name="kind">The symbol kind Roslyn should call it for.</param>
    public static CheckRule<T> OnSymbol<T>(DiagnosticDescriptor descriptor, SymbolKind kind)
        where T : class, ISymbol =>
        new(
            descriptor,
            (context, analyze) => context.RegisterSymbolAction(
                c =>
                {
                    if (c.Symbol is T symbol)
                        analyze(symbol, symbol, c.Options, c.ReportDiagnostic);
                },
                kind),
            symbol => symbol.Locations[0],
            symbol => [symbol.Name]);
}
