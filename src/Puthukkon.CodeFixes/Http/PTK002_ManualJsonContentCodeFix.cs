using System.Collections.Generic;
using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.CodeFixes.Http;

/// <summary>Fixes PTK002: sends the model with <c>PostAsJsonAsync</c>, <c>PutAsJsonAsync</c> or <c>PatchAsJsonAsync</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK002_ManualJsonContentCodeFix)), Shared]
public sealed class PTK002_ManualJsonContentCodeFix() : PuthukkonCodeFixProvider("PTK002", FixResources.PTK002_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var send = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        if (HttpJsonWrite.TryMatch(send, context.Model, context.CancellationToken) is not { } match)
            return;

        var arguments = new List<ExpressionSyntax> { send.ArgumentList.Arguments[0].Expression, match.Json.Input };
        if (match.Json.Options is { } options)
            arguments.Add(options);
        else if (diagnostic.Properties[DiagnosticProperties.Fix] == "DefaultOptions")
            arguments.Add(context.ImportedMember("System.Text.Json", "JsonSerializerOptions", SyntaxFactory.IdentifierName("Default")));
        if (send.ArgumentList.Arguments.Count == 3)
            arguments.Add(send.ArgumentList.Arguments[2].Expression);

        SimpleNameSyntax name = match.Json.TypeArguments is { } typeArguments
            ? SyntaxFactory.GenericName(SyntaxFactory.Identifier(match.Replacement), typeArguments.WithoutTrivia())
            : SyntaxFactory.IdentifierName(match.Replacement);
        var receiver = (MemberAccessExpressionSyntax)send.Expression;
        var replacement = SyntaxFactory.InvocationExpression(receiver.WithName(name), FixSyntax.Arguments([.. arguments])).WithTriviaFrom(send);

        context.AddUsing("System.Net.Http.Json");
        context.TrimUsing("Newtonsoft.Json");
        context.TrimUsing("System.Text.Json");
        context.TrimUsing("System.Text");
        context.Editor.ReplaceNode(send, replacement);
        if (match.Removed.Count == 0)
            return;

        var statement = send.FirstAncestorOrSelf<StatementSyntax>()!;
        var leading = FixSyntax.MergeLeading([.. match.Removed, statement]);
        context.Editor.ReplaceNode(statement, (current, _) => current.WithLeadingTrivia(leading));
        foreach (var removed in match.Removed)
            context.Editor.RemoveNode(removed, SyntaxRemoveOptions.KeepNoTrivia);
    }
}
