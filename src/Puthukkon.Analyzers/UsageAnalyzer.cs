using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers;

/// <summary>
/// Base class for hints that only depend on the use of an API but need a filter (Tier 1b). Rules without a filter
/// need no class: they are listed in <c>rules.json</c>. Message argument 0 is the API, argument 1 the suffix from
/// <see cref="Note"/>.
/// </summary>
public abstract class UsageAnalyzer(DiagnosticDescriptor rule, params Usage[] usages) : PuthukkonAnalyzer(rule)
{
    /// <summary>True when the SDK already reports the API as obsolete on modern .NET, so only older projects are told.</summary>
    protected virtual bool SkipObsolete => false;

    /// <summary>Whether the rule makes sense for this project, e.g. because the replacement exists.</summary>
    protected virtual bool AppliesTo(CompilationCapabilities capabilities) => true;

    /// <summary>Narrows matches of operations.</summary>
    protected virtual bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) => true;

    /// <summary>Narrows matches of type declarations.</summary>
    protected virtual bool Accepts(INamedTypeSymbol type, CompilationCapabilities capabilities) => true;

    /// <summary>Text after the message, e.g. the package to add.</summary>
    protected virtual string Note(CompilationCapabilities capabilities) => Suffix.None;

    /// <inheritdoc />
    protected sealed override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!AppliesTo(capabilities))
            return;

        var known = UsageMatcher.Resolve(usages, capabilities, SkipObsolete);
        if (known.IsEmpty)
            return;

        var note = Note(capabilities);
        UsageMatcher.Register(
            context,
            known,
            SkipObsolete,
            (operation, containing) => Accepts(operation, containing, capabilities),
            type => Accepts(type, capabilities),
            (location, api) => Finding(location, null, [api, note]));
    }

    /// <summary>True when the symbol is marked <c>[Obsolete]</c>, i.e. the compiler already reports its use.</summary>
    protected static bool IsObsolete(ISymbol symbol) => UsageMatcher.IsObsolete(symbol);
}

/// <summary>Finds uses of APIs. Shared by <see cref="UsageAnalyzer"/> and the usage rules of <c>rules.json</c>.</summary>
internal static class UsageMatcher
{
    /// <summary>The usages whose type exists in this compilation; a rule with none stays silent.</summary>
    public static ImmutableArray<(Usage Usage, INamedTypeSymbol Type)> Resolve(
        IEnumerable<Usage> usages, CompilationCapabilities capabilities, bool skipObsolete)
    {
        var known = ImmutableArray.CreateBuilder<(Usage, INamedTypeSymbol)>();
        foreach (var usage in usages)
        {
            if (capabilities.GetType(usage.Type) is { } type && !(skipObsolete && IsObsolete(type)))
                known.Add((usage, type));
        }

        return known.ToImmutable();
    }

    /// <summary>Registers one action per kind of use.</summary>
    /// <param name="context">The compilation.</param>
    /// <param name="known">Usages from <see cref="Resolve"/>.</param>
    /// <param name="skipObsolete">Ignore members marked <c>[Obsolete]</c>.</param>
    /// <param name="acceptsOperation">Narrows matches of operations: the operation and the containing symbol.</param>
    /// <param name="acceptsType">Narrows matches of type declarations.</param>
    /// <param name="report">Creates the diagnostic: location and the name of the API.</param>
    public static void Register(
        CompilationStartAnalysisContext context,
        ImmutableArray<(Usage Usage, INamedTypeSymbol Type)> known,
        bool skipObsolete,
        Func<IOperation, ISymbol, bool> acceptsOperation,
        Func<INamedTypeSymbol, bool> acceptsType,
        Func<Location, string, Diagnostic> report)
    {
        foreach (var group in known.GroupBy(u => u.Usage.Kind))
            Register(context, group.Key, group.ToImmutableArray(), skipObsolete, acceptsOperation, acceptsType, report);
    }

    /// <summary>True when the symbol is marked <c>[Obsolete]</c>, i.e. the compiler already reports its use.</summary>
    public static bool IsObsolete(ISymbol symbol) => symbol.HasAttribute("System", "ObsoleteAttribute");

    private static void Register(
        CompilationStartAnalysisContext context,
        UsageKind kind,
        ImmutableArray<(Usage Usage, INamedTypeSymbol Type)> usages,
        bool skipObsolete,
        Func<IOperation, ISymbol, bool> acceptsOperation,
        Func<INamedTypeSymbol, bool> acceptsType,
        Func<Location, string, Diagnostic> report)
    {
        switch (kind)
        {
            case UsageKind.New:
                context.RegisterOperationAction(
                    c =>
                    {
                        var creation = (IObjectCreationOperation)c.Operation;
                        if (creation.Constructor is { } constructor)
                            Check(c, constructor, CreationLocation(creation.Syntax), constructor.ContainingType.Name);
                    },
                    OperationKind.ObjectCreation);
                break;

            case UsageKind.Call:
                context.RegisterOperationAction(
                    c =>
                    {
                        var method = ((IInvocationOperation)c.Operation).TargetMethod;
                        method = method.ReducedFrom ?? method;
                        Check(c, method, c.Operation.Syntax.GetLocation(), $"{method.ContainingType.Name}.{method.Name}");
                    },
                    OperationKind.Invocation);
                break;

            case UsageKind.Member:
                context.RegisterOperationAction(
                    c =>
                    {
                        var member = ((IMemberReferenceOperation)c.Operation).Member;
                        var name = member is IPropertySymbol { IsIndexer: true } ? member.ContainingType.Name : $"{member.ContainingType.Name}.{member.Name}";
                        Check(c, member, c.Operation.Syntax.GetLocation(), name);
                    },
                    OperationKind.PropertyReference, OperationKind.FieldReference);
                break;

            case UsageKind.Derive:
                context.RegisterSymbolAction(
                    c =>
                    {
                        var type = (INamedTypeSymbol)c.Symbol;
                        foreach (var (_, wanted) in usages)
                        {
                            var isDerived = type.BaseType?.OriginalDefinition.Is(wanted) == true
                                || (type.TypeKind is TypeKind.Class or TypeKind.Struct && type.Interfaces.Any(i => i.OriginalDefinition.Is(wanted)));
                            if (isDerived && acceptsType(type))
                            {
                                c.ReportDiagnostic(report(type.Locations[0], type.Name));
                                return;
                            }
                        }
                    },
                    SymbolKind.NamedType);
                break;

            case UsageKind.Attribute:
                context.RegisterSyntaxNodeAction(
                    c =>
                    {
                        if (c.SemanticModel.GetSymbolInfo(c.Node, c.CancellationToken).Symbol is IMethodSymbol constructor
                            && usages.Any(u => constructor.ContainingType.Is(u.Type)))
                        {
                            c.ReportDiagnostic(report(c.Node.GetLocation(), ((AttributeSyntax)c.Node).Name.ToString()));
                        }
                    },
                    SyntaxKind.Attribute);
                break;
        }

        void Check(OperationAnalysisContext c, ISymbol member, Location location, string display)
        {
            foreach (var (usage, type) in usages)
            {
                if (!member.ContainingType.OriginalDefinition.Is(type) || !(kind == UsageKind.New || usage.Matches(member)))
                    continue;
                if (skipObsolete && IsObsolete(member) || !acceptsOperation(c.Operation, c.ContainingSymbol))
                    return;

                c.ReportDiagnostic(report(location, display));
                return;
            }
        }
    }

    /// <summary>From <c>new</c> to the closing parenthesis, without a possibly long initializer.</summary>
    private static Location CreationLocation(SyntaxNode creation) => PuthukkonAnalyzer.CreationSpan(creation);
}
