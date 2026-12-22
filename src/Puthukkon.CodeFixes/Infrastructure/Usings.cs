using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes;

/// <summary>Adds and removes using directives with minimal, predictable changes.</summary>
internal static class Usings
{
    /// <summary>Adds <c>using ns;</c> unless a using, a global using or the enclosing namespace already covers it.</summary>
    public static CompilationUnitSyntax Add(CompilationUnitSyntax root, SemanticModel originalModel, string ns)
    {
        var position = originalModel.SyntaxTree.GetRoot().DescendantNodes().OfType<MemberDeclarationSyntax>()
            .FirstOrDefault(m => m is not BaseNamespaceDeclarationSyntax)?.SpanStart ?? 0;
        foreach (var scope in originalModel.GetImportScopes(position))
        {
            if (scope.Imports.Any(i => i.NamespaceOrType is INamespaceSymbol s && s.ToDisplayString() == ns))
                return root;
        }

        var container = root.DescendantNodes(n => n is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .OfType<BaseNamespaceDeclarationSyntax>().FirstOrDefault();
        var enclosing = container?.Name.ToString();
        if (enclosing is not null && (enclosing == ns || enclosing.StartsWith(ns + ".", StringComparison.Ordinal)))
            return root;

        // Follow the file's convention: usings inside the namespace stay inside.
        if (root.Usings.Count == 0 && container is { Usings.Count: > 0 })
            return root.ReplaceNode(container, container.WithUsings(Insert(container.Usings, ns)));

        if (root.Usings.Count == 0)
        {
            var newline = EndOfLine(root);
            var directive = Directive(ns, newline);
            var first = root.GetFirstToken(includeZeroWidth: true);
            // Keep a file header (license comment) above the new using.
            var moved = root.ReplaceToken(first, first.WithLeadingTrivia(newline));
            return moved.WithUsings(SyntaxFactory.SingletonList(directive.WithLeadingTrivia(first.LeadingTrivia)));
        }

        return root.WithUsings(Insert(root.Usings, ns));
    }

    /// <summary>Removes the listed usings when they were needed before the fix and are not needed after it.</summary>
    public static async Task<Document> TrimAsync(Document before, Document after, IReadOnlyCollection<string> namespaces, CancellationToken ct)
    {
        if (namespaces.Count == 0)
            return after;

        var unusedBefore = await UnnecessaryAsync(before, namespaces, ct).ConfigureAwait(false);
        var unusedAfter = await UnnecessaryAsync(after, namespaces, ct).ConfigureAwait(false);
        var names = new HashSet<string>(unusedBefore.Select(u => u.Name!.ToString()));
        var remove = unusedAfter.Where(u => !names.Contains(u.Name!.ToString())).ToList();
        if (remove.Count == 0)
            return after;

        var root = (await after.GetSyntaxRootAsync(ct).ConfigureAwait(false))!;
        var firstToken = root.GetFirstToken(includeZeroWidth: true);
        var header = remove.Any(u => u.GetFirstToken() == firstToken) ? firstToken.LeadingTrivia : default;
        root = root.RemoveNodes(remove, SyntaxRemoveOptions.KeepUnbalancedDirectives)!;
        if (header.Any(FixSyntax.IsComment))
        {
            var newFirst = root.GetFirstToken(includeZeroWidth: true);
            root = root.ReplaceToken(newFirst, newFirst.WithLeadingTrivia(header.AddRange(newFirst.LeadingTrivia)));
        }

        return after.WithSyntaxRoot(root);
    }

    private static async Task<List<UsingDirectiveSyntax>> UnnecessaryAsync(Document document, IReadOnlyCollection<string> namespaces, CancellationToken ct)
    {
        var model = await document.GetSemanticModelAsync(ct).ConfigureAwait(false);
        var root = await document.GetSyntaxRootAsync(ct).ConfigureAwait(false);
        return model!.GetDiagnostics(cancellationToken: ct)
            .Where(d => d.Id == "CS8019")
            .Select(d => root!.FindNode(d.Location.SourceSpan).FirstAncestorOrSelf<UsingDirectiveSyntax>())
            .OfType<UsingDirectiveSyntax>()
            .Where(u => u is { Alias: null, Name: not null } && u.StaticKeyword.IsKind(SyntaxKind.None) && namespaces.Contains(u.Name.ToString()))
            .ToList();
    }

    private static SyntaxList<UsingDirectiveSyntax> Insert(SyntaxList<UsingDirectiveSyntax> usings, string ns)
    {
        var index = 0;
        for (var i = 0; i < usings.Count; i++)
        {
            var current = usings[i];
            if (current.Alias is null && current.StaticKeyword.IsKind(SyntaxKind.None) && current.GlobalKeyword.IsKind(SyntaxKind.None)
                && Compare(current.Name!.ToString(), ns) < 0)
            {
                index = i + 1;
            }
            else if (current.GlobalKeyword.IsKind(SyntaxKind.GlobalKeyword))
            {
                index = i + 1;
            }
        }

        var directive = Directive(ns, EndOfLine(usings[0]));
        if (index == 0)
        {
            // The new directive takes over the header comment of the old first one.
            directive = directive.WithLeadingTrivia(usings[0].GetLeadingTrivia());
            usings = usings.Replace(usings[0], usings[0].WithLeadingTrivia(Indentation(usings[0])));
        }
        else
        {
            directive = directive.WithLeadingTrivia(Indentation(usings[0]));
        }

        return usings.Insert(index, directive);
    }

    private static int Compare(string left, string right)
    {
        var leftSystem = left == "System" || left.StartsWith("System.", StringComparison.Ordinal);
        var rightSystem = right == "System" || right.StartsWith("System.", StringComparison.Ordinal);
        return leftSystem != rightSystem ? (leftSystem ? -1 : 1) : string.CompareOrdinal(left, right);
    }

    private static SyntaxTriviaList Indentation(SyntaxNode node)
    {
        var last = node.GetLeadingTrivia().LastOrDefault();
        return last.IsKind(SyntaxKind.WhitespaceTrivia) ? SyntaxFactory.TriviaList(last) : SyntaxFactory.TriviaList();
    }

    private static UsingDirectiveSyntax Directive(string ns, SyntaxTrivia newline) =>
        SyntaxFactory.UsingDirective(SyntaxFactory.ParseName(ns))
            .WithUsingKeyword(SyntaxFactory.Token(SyntaxFactory.TriviaList(), SyntaxKind.UsingKeyword, SyntaxFactory.TriviaList(SyntaxFactory.Space)))
            .WithTrailingTrivia(newline);

    private static SyntaxTrivia EndOfLine(SyntaxNode node)
    {
        var existing = node.DescendantTrivia().FirstOrDefault(t => t.IsKind(SyntaxKind.EndOfLineTrivia));
        return existing.IsKind(SyntaxKind.EndOfLineTrivia) ? existing : SyntaxFactory.LineFeed;
    }
}
