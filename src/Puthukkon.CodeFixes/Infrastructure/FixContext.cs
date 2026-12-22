using System.Collections.Generic;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Editing;
using Microsoft.CodeAnalysis.Formatting;
using Microsoft.CodeAnalysis.Simplification;

namespace Puthukkon.CodeFixes;

/// <summary>Everything a fix needs to edit one document. All nodes passed in belong to the original tree.</summary>
public sealed class FixContext(Document document, SyntaxNode root, SemanticModel model, SyntaxEditor editor, CancellationToken cancellationToken)
{
    private readonly SortedSet<string> _usingsToAdd = new(System.StringComparer.Ordinal);
    private readonly SortedSet<string> _usingsToTrim = new(System.StringComparer.Ordinal);

    private readonly HashSet<SyntaxNode> _done = [];

    /// <summary>True the first time it is called for a node; keeps fix-all from editing shared nodes twice.</summary>
    public bool Once(SyntaxNode node) => _done.Add(node);

    public Document Document { get; } = document;

    public SyntaxNode Root { get; } = root;

    public SemanticModel Model { get; } = model;

    public SyntaxEditor Editor { get; } = editor;

    public CancellationToken CancellationToken { get; } = cancellationToken;

    internal IReadOnlyCollection<string> UsingsToAdd => _usingsToAdd;

    internal IReadOnlyCollection<string> UsingsToTrim => _usingsToTrim;

    /// <summary>Makes sure <c>using ns;</c> (or a global using) is present after the fix.</summary>
    public void AddUsing(string ns) => _usingsToAdd.Add(ns);

    /// <summary>Removes <c>using ns;</c> when this fix made it unnecessary.</summary>
    public void TrimUsing(string ns) => _usingsToTrim.Add(ns);

    /// <summary>
    /// A type reference that the simplifier shortens. The namespace is imported so the short name can be used.
    /// </summary>
    public NameSyntax TypeName(string ns, string name)
    {
        AddUsing(ns);
        return SyntaxFactory.ParseName($"global::{ns}.{name}").WithAdditionalAnnotations(Simplifier.Annotation);
    }

    /// <summary>Same as <see cref="TypeName"/>, as the target of a member access.</summary>
    public MemberAccessExpressionSyntax Member(string ns, string type, SimpleNameSyntax member) =>
        SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression,
            ((MemberAccessExpressionSyntax)SyntaxFactory.ParseExpression($"global::{ns}.{type}")).WithAdditionalAnnotations(Simplifier.Annotation),
            member);

    /// <summary><see cref="Member(string, string, SimpleNameSyntax)"/> with an import for the namespace.</summary>
    public MemberAccessExpressionSyntax ImportedMember(string ns, string type, SimpleNameSyntax member)
    {
        AddUsing(ns);
        return Member(ns, type, member);
    }

    /// <summary>Makes a type and all types around it partial.</summary>
    public void MakePartial(SyntaxNode member)
    {
        foreach (var node in member.AncestorsAndSelf())
        {
            if (node is TypeDeclarationSyntax type && Once(type))
                Editor.ReplaceNode(type, (current, _) =>
                    FixSyntax.WithModifier((TypeDeclarationSyntax)current, SyntaxKind.PartialKeyword).WithAdditionalAnnotations(FixSyntax.TidyFirstMember));
        }
    }

    /// <summary>Marks a node for formatting.</summary>
    public static T Format<T>(T node)
        where T : SyntaxNode => node.WithAdditionalAnnotations(Formatter.Annotation);
}
