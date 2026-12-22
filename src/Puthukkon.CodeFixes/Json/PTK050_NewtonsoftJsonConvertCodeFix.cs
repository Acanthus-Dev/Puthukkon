using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.CodeFixes.Json;

/// <summary>Fixes PTK050: replaces <c>JsonConvert</c> with <c>JsonSerializer</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK050_NewtonsoftJsonConvertCodeFix)), Shared]
public sealed class PTK050_NewtonsoftJsonConvertCodeFix() : PuthukkonCodeFixProvider("PTK050", FixResources.PTK050_Fix)
{
    private const string Namespace = "System.Text.Json";

    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var invocation = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        if (JsonCall.TryMatch(invocation, context.Model, context.CancellationToken) is not { } call)
            return;

        var options = diagnostic.Properties[DiagnosticProperties.Fix] switch
        {
            "DeserializeWeb" => context.ImportedMember(Namespace, "JsonSerializerOptions", SyntaxFactory.IdentifierName("Web")),
            "DeserializeDefaults" => SyntaxFactory.ObjectCreationExpression(
                    SyntaxFactory.Token(SyntaxKind.NewKeyword).WithTrailingTrivia(SyntaxFactory.Space),
                    context.TypeName(Namespace, "JsonSerializerOptions"),
                    FixSyntax.Arguments(context.ImportedMember(Namespace, "JsonSerializerDefaults", SyntaxFactory.IdentifierName("Web"))),
                    null),
            _ => (ExpressionSyntax?)null,
        };

        var method = call.IsSerialize ? "Serialize" : "Deserialize";
        SimpleNameSyntax name = call.TypeArguments is { } typeArguments
            ? SyntaxFactory.GenericName(SyntaxFactory.Identifier(method), typeArguments)
            : SyntaxFactory.IdentifierName(method);
        var target = context.ImportedMember(Namespace, "JsonSerializer", name);
        context.TrimUsing("Newtonsoft.Json");
        context.Editor.ReplaceNode(invocation, (current, _) =>
        {
            var input = ((InvocationExpressionSyntax)current).ArgumentList.Arguments[0].Expression;
            return SyntaxFactory.InvocationExpression(target, FixSyntax.Arguments(input, options)).WithTriviaFrom(invocation);
        });
    }
}
