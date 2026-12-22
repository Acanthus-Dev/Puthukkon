using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Microsoft.CodeAnalysis.Text;
using Puthukkon.Core;

namespace Puthukkon.Analyzers;

/// <summary>How a type or member is used.</summary>
public enum UsageKind
{
    /// <summary><c>new T(...)</c>.</summary>
    New,

    /// <summary>A call of a method (extension methods included).</summary>
    Call,

    /// <summary>A read or write of a property or field.</summary>
    Member,

    /// <summary>A type that derives directly from a class or implements an interface itself.</summary>
    Derive,

    /// <summary>An attribute.</summary>
    Attribute,
}

/// <summary>A legacy API that a <see cref="UsageAnalyzer"/> looks for.</summary>
/// <param name="Kind">The kind of use.</param>
/// <param name="Type">Metadata name of the type.</param>
/// <param name="Members">Member names; empty for all.</param>
public sealed record Usage(UsageKind Kind, string Type, ImmutableArray<string> Members)
{
    public static Usage New(string type) => new(UsageKind.New, type, ImmutableArray<string>.Empty);

    public static Usage Call(string type, params string[] members) => new(UsageKind.Call, type, ImmutableArray.Create(members));

    public static Usage Member(string type, params string[] members) => new(UsageKind.Member, type, ImmutableArray.Create(members));

    public static Usage Derive(string type) => new(UsageKind.Derive, type, ImmutableArray<string>.Empty);

    public static Usage Attribute(string type) => new(UsageKind.Attribute, type, ImmutableArray<string>.Empty);

    internal bool Matches(ISymbol member) => Members.IsEmpty || Members.Contains(member.Name);
}

/// <summary>
/// Base class for hints that only depend on the use of an API. Message argument 0 is the API, argument 1 the suffix from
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

        var known = new List<(Usage Usage, INamedTypeSymbol Type)>();
        foreach (var usage in usages)
        {
            if (capabilities.GetType(usage.Type) is { } type && !(SkipObsolete && IsObsolete(type)))
                known.Add((usage, type));
        }

        var note = known.Count == 0 ? "" : Note(capabilities);
        foreach (var group in known.GroupBy(u => u.Usage.Kind))
            Register(context, capabilities, group.Key, group.ToImmutableArray(), note);
    }

    private void Register(
        CompilationStartAnalysisContext context, CompilationCapabilities capabilities, UsageKind kind, ImmutableArray<(Usage Usage, INamedTypeSymbol Type)> usages, string note)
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
                            if (isDerived && Accepts(type, capabilities))
                            {
                                c.ReportDiagnostic(Finding(type.Locations[0], null, [type.Name, note]));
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
                            c.ReportDiagnostic(Finding(c.Node.GetLocation(), null, [((AttributeSyntax)c.Node).Name.ToString(), note]));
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
                if (SkipObsolete && IsObsolete(member) || !Accepts(c.Operation, c.ContainingSymbol, capabilities))
                    return;

                c.ReportDiagnostic(Finding(location, null, [display, note]));
                return;
            }
        }
    }

    /// <summary>From <c>new</c> to the closing parenthesis, without a possibly long initializer.</summary>
    protected static Location CreationLocation(SyntaxNode creation)
    {
        var end = creation switch
        {
            ObjectCreationExpressionSyntax o => o.ArgumentList?.Span.End ?? o.Type.Span.End,
            ImplicitObjectCreationExpressionSyntax i => i.ArgumentList.Span.End,
            _ => creation.Span.End,
        };
        return Location.Create(creation.SyntaxTree, TextSpan.FromBounds(creation.SpanStart, end));
    }

    /// <summary>True when the symbol is marked <c>[Obsolete]</c>, i.e. the compiler already reports its use.</summary>
    protected static bool IsObsolete(ISymbol symbol) => symbol.HasAttribute("System", "ObsoleteAttribute");
}
