using System.Composition;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Exceptions;

/// <summary>Fixes PTK301: logger.LogError(ex.Message) → logger.LogError(ex, "message").</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK301_LogExceptionMessageCodeFix)), Shared]
public sealed class PTK301_LogExceptionMessageCodeFix() : PuthukkonCodeFixProvider("PTK301", FixResources.PTK301_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var name = SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!);
        var arguments = call.ArgumentList.Arguments.ToList();
        // LogLevel and EventId come before the exception.
        var position = arguments.FindIndex(a => context.Model.GetOperation(a, context.CancellationToken) is IArgumentOperation { Parameter.Name: "message" });
        if (diagnostic.Properties[DiagnosticProperties.Fix] == "Template")
        {
            arguments.RemoveRange(position, arguments.Count - position);
            arguments.Add(SyntaxFactory.Argument(FixText.Literal("{Message}")));
            arguments.Add(SyntaxFactory.Argument(SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, name, SyntaxFactory.IdentifierName("Message"))));
        }

        arguments.Insert(position, SyntaxFactory.Argument(name));
        context.Editor.ReplaceNode(call.ArgumentList, FixSyntax.Arguments(arguments.Select(a => a.WithoutTrivia())).WithTriviaFrom(call.ArgumentList));
    }
}
