using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Web;

/// <summary>Fixes PTK103: Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK103_CreateResponseCodeFix)), Shared]
public sealed class PTK103_CreateResponseCodeFix() : PuthukkonCodeFixProvider("PTK103", FixResources.PTK103_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        // The return type changes, so every return of the action has to change with it.
        var method = node.FirstAncestorOrSelf<MethodDeclarationSyntax>()!;
        if (!context.Once(method))
            return;

        context.Editor.ReplaceNode(method.ReturnType, context.TypeName("System.Web.Http", "IHttpActionResult").WithTriviaFrom(method.ReturnType));
        context.TrimUsing("System.Net.Http");
        context.TrimUsing("System.Net");

        var returned = method.ExpressionBody is { } arrow
            ? new[] { arrow.Expression }
            : method.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Select(r => r.Expression!);
        foreach (var call in returned.OfType<InvocationExpressionSyntax>())
        {
            var status = ((MemberAccessExpressionSyntax)call.ArgumentList.Arguments[0].Expression).Name.Identifier.ValueText;
            var name = SyntaxFactory.IdentifierName(status == "OK" ? "Ok" : status);
            context.Editor.ReplaceNode(call, (current, _) =>
                SyntaxFactory.InvocationExpression(name, FixSyntax.Arguments(((InvocationExpressionSyntax)current).ArgumentList.Arguments.Skip(1))).WithTriviaFrom(call));
        }
    }
}
