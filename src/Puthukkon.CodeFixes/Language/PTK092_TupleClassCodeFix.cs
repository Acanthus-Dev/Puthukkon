using System;
using System.Collections.Generic;
using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Language;

/// <summary>Fixes PTK092: Tuple&lt;T1, T2&gt; → value tuples.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK092_TupleClassCodeFix)), Shared]
public sealed class PTK092_TupleClassCodeFix() : PuthukkonCodeFixProvider("PTK092", FixResources.PTK092_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>()!;
        var types = method.ReturnType is QualifiedNameSyntax qualified ? ((GenericNameSyntax)qualified.Right).TypeArgumentList.Arguments : ((GenericNameSyntax)method.ReturnType).TypeArgumentList.Arguments;
        var creations = method.ExpressionBody is { } arrow
            ? [arrow.Expression]
            : method.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Select(r => r.Expression!).ToArray();

        var names = Names(creations.Select(c => Arguments(c).Select(a => a.Expression).ToList()).ToList(), types.Count);
        var tuple = "(" + string.Join(", ", types.Select((t, i) => names is null ? t.WithoutTrivia().ToString() : $"{t.WithoutTrivia()} {names[i]}")) + ")";
        context.Editor.ReplaceNode(method.ReturnType, SyntaxFactory.ParseTypeName(tuple).WithTriviaFrom(method.ReturnType));
        foreach (var creation in creations)
        {
            context.Editor.ReplaceNode(creation, (current, _) =>
                SyntaxFactory.TupleExpression(FixSyntax.Arguments(Arguments((ExpressionSyntax)current).Select(a => a.WithNameColon(null).WithoutTrivia())).Arguments).WithTriviaFrom(creation));
        }

        context.TrimUsing("System");
    }

    private static SeparatedSyntaxList<ArgumentSyntax> Arguments(ExpressionSyntax creation) => creation is InvocationExpressionSyntax call
        ? call.ArgumentList.Arguments
        : ((ObjectCreationExpressionSyntax)creation).ArgumentList!.Arguments;

    // Names come from the variables that are returned, when every return agrees.
    private static List<string>? Names(List<List<ExpressionSyntax>> returns, int count)
    {
        var names = new List<string>();
        for (var i = 0; i < count; i++)
        {
            var candidates = returns.Select(r => r[i] is IdentifierNameSyntax id ? id.Identifier.Text.TrimStart('_') : null).Distinct().ToList();
            if (candidates.Count != 1 || candidates[0] is not { Length: > 0 } name || names.Contains(name) || name.StartsWith("Item", StringComparison.Ordinal) || !SyntaxFacts.IsValidIdentifier(name) || SyntaxFacts.GetKeywordKind(name) != SyntaxKind.None)
                return null;
            names.Add(name);
        }

        return names;
    }
}
