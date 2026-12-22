using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.CodeFixes.Http;

/// <summary>Fixes PTK001: collapses the chain into <c>GetFromJsonAsync</c> or <c>ReadFromJsonAsync</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK001_ManualJsonDeserializationCodeFix)), Shared]
public sealed class PTK001_ManualJsonDeserializationCodeFix() : PuthukkonCodeFixProvider("PTK001", FixResources.PTK001_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        if (JsonCall.TryMatch(invocation, context.Model, context.CancellationToken) is not { } json
            || HttpJsonRead.TryMatch(json, context.Model, context.CancellationToken) is not { } match)
        {
            return;
        }

        ExpressionSyntax call;
        if (match.Get is { } get)
        {
            var arguments = get.ArgumentList.Arguments.Select(a => a.Expression).ToList();
            if (json.Options is not null)
                arguments.Insert(1, json.Options);
            call = Call(((MemberAccessExpressionSyntax)get.Expression).Expression, "GetFromJsonAsync", FixSyntax.Arguments([.. arguments]));
        }
        else
        {
            var token = match.Read.ArgumentList.Arguments.FirstOrDefault()?.Expression;
            var arguments = FixSyntax.Arguments(json.Options, json.Options is null ? null : token);
            if (json.Options is null && token is not null)
            {
                // The overload without options is newer; the named argument works on every version.
                arguments = FixSyntax.Arguments([SyntaxFactory.Argument(token.WithoutTrivia())
                    .WithNameColon(SyntaxFactory.NameColon(SyntaxFactory.IdentifierName("cancellationToken"), SyntaxFactory.Token(SyntaxKind.ColonToken).WithTrailingTrivia(SyntaxFactory.Space)))]);
            }

            call = Call(match.Content, "ReadFromJsonAsync", arguments);
        }

        if (match.ConfigureAwait is not null)
        {
            call = SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, call, SyntaxFactory.IdentifierName("ConfigureAwait")),
                FixSyntax.Arguments(match.ConfigureAwait));
        }

        context.AddUsing("System.Net.Http.Json");
        context.TrimUsing("Newtonsoft.Json");
        context.TrimUsing("System.Text.Json");

        var replacement = FixSyntax.Await(call, invocation.Parent, invocation);
        if (match.Removed.Count == 0)
        {
            context.Editor.ReplaceNode(invocation, replacement);
            return;
        }

        var statement = match.Removed[0].Parent!.ChildNodes().OfType<StatementSyntax>().First(s => s.Span.Contains(invocation.Span));
        var leading = FixSyntax.MergeLeading([.. match.Removed, statement]);
        context.Editor.ReplaceNode(invocation, replacement);
        context.Editor.ReplaceNode(statement, (current, _) => current.WithLeadingTrivia(leading));
        foreach (var removed in match.Removed)
            context.Editor.RemoveNode(removed, SyntaxRemoveOptions.KeepNoTrivia);

        InvocationExpressionSyntax Call(ExpressionSyntax receiver, string method, ArgumentListSyntax arguments) =>
            SyntaxFactory.InvocationExpression(
                SyntaxFactory.MemberAccessExpression(
                    SyntaxKind.SimpleMemberAccessExpression,
                    receiver.WithoutTrivia(),
                    SyntaxFactory.GenericName(SyntaxFactory.Identifier(method), json.TypeArguments!.WithoutTrivia())),
                arguments);
    }
}
