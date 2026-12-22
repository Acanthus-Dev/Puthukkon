using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.DependencyInjection;

/// <summary>Fixes PTK135: (T)provider.GetService(typeof(T)) → GetService&lt;T&gt;() / GetRequiredService&lt;T&gt;().</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK135_GenericGetServiceCodeFix)), Shared]
public sealed class PTK135_GenericGetServiceCodeFix() : PuthukkonCodeFixProvider("PTK135", FixResources.PTK135_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var cast = node.FirstAncestorOrSelf<ExpressionSyntax>(e => e is CastExpressionSyntax or BinaryExpressionSyntax)!;
        var call = cast.DescendantNodes().OfType<InvocationExpressionSyntax>().First();
        var type = ((TypeOfExpressionSyntax)SyntaxQueries.Unwrap(call.ArgumentList.Arguments[0].Expression)).Type;
        var name = SyntaxFactory.GenericName(diagnostic.Properties[DiagnosticProperties.Name]!).AddTypeArgumentListArguments(type.WithoutTrivia());
        context.AddUsing("Microsoft.Extensions.DependencyInjection");

        // ((T)x.GetService(typeof(T))).Run(): the parentheses are no longer needed either.
        SyntaxNode replaced = cast.Parent is ParenthesizedExpressionSyntax parenthesized ? parenthesized : cast;
        context.Editor.ReplaceNode(replaced, SyntaxFactory.InvocationExpression(((MemberAccessExpressionSyntax)call.Expression).WithName(name)).WithTriviaFrom(replaced));
    }
}
