using System;
using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Testing;

/// <summary>Fixes PTK190: [ExpectedException] → Assert.ThrowsExactly / Assert.ThrowsException.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK190_ExpectedExceptionCodeFix)), Shared]
public sealed class PTK190_ExpectedExceptionCodeFix() : PuthukkonCodeFixProvider("PTK190", FixResources.PTK190_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var attribute = node.FirstAncestorOrSelf<AttributeSyntax>()!;
        var method = attribute.FirstAncestorOrSelf<MethodDeclarationSyntax>()!;
        var type = ((TypeOfExpressionSyntax)attribute.ArgumentList!.Arguments[0].Expression).Type.WithoutTrivia();
        var name = diagnostic.Properties[DiagnosticProperties.Name]!;
        var isAsync = name.EndsWith("Async", System.StringComparison.Ordinal);
        var target = SyntaxFactory.MemberAccessExpression(
            SyntaxKind.SimpleMemberAccessExpression, SyntaxFactory.IdentifierName("Assert"),
            SyntaxFactory.GenericName(name).AddTypeArgumentListArguments(type));

        // The whole body moves into the lambda: any line could have thrown the exception.
        context.Editor.ReplaceNode(method, (current, _) =>
        {
            var declaration = (MethodDeclarationSyntax)current;
            var lambda = SyntaxFactory.ParenthesizedLambdaExpression(SyntaxFactory.ParameterList(), declaration.Body!.WithoutTrivia());
            if (isAsync)
                lambda = lambda.WithAsyncKeyword(SyntaxFactory.Token(SyntaxKind.AsyncKeyword).WithTrailingTrivia(SyntaxFactory.Space));
            ExpressionSyntax assert = SyntaxFactory.InvocationExpression(target, SyntaxFactory.ArgumentList(SyntaxFactory.SingletonSeparatedList(SyntaxFactory.Argument(lambda))));
            if (isAsync)
                assert = SyntaxFactory.AwaitExpression(assert);

            var body = SyntaxFactory.Block(SyntaxFactory.ExpressionStatement(assert)).NormalizeInner(declaration.Body!);
            return RemoveAttribute(declaration, attribute).WithBody(body);
        });
    }

    private static MethodDeclarationSyntax RemoveAttribute(MethodDeclarationSyntax method, AttributeSyntax attribute)
    {
        var list = method.AttributeLists.First(l => l.Attributes.Any(a => a.IsEquivalentTo(attribute)));
        var index = method.AttributeLists.IndexOf(list);
        if (list.Attributes.Count > 1)
        {
            var found = list.Attributes.First(a => a.IsEquivalentTo(attribute));
            return method.WithAttributeLists(method.AttributeLists.Replace(list, list.WithAttributes(list.Attributes.Remove(found))));
        }

        var leading = method.GetLeadingTrivia();
        return method.WithAttributeLists(method.AttributeLists.RemoveAt(index)).WithLeadingTrivia(leading);
    }
}
