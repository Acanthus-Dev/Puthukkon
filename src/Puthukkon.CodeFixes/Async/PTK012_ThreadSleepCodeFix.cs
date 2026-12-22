using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK012: <c>Thread.Sleep(x)</c> → <c>await Task.Delay(x, token)</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK012_ThreadSleepCodeFix)), Shared]
public sealed class PTK012_ThreadSleepCodeFix() : PuthukkonCodeFixProvider("PTK012", FixResources.PTK012_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var sleep = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var token = diagnostic.Properties[DiagnosticProperties.Name];
        var target = context.ImportedMember("System.Threading.Tasks", "Task", SyntaxFactory.IdentifierName("Delay"));
        context.TrimUsing("System.Threading");
        context.Editor.ReplaceNode(sleep, (current, _) =>
        {
            var duration = ((InvocationExpressionSyntax)current).ArgumentList.Arguments.Single().Expression;
            var arguments = FixSyntax.Arguments(duration, token is null ? null : SyntaxFactory.IdentifierName(token));
            return FixSyntax.Await(SyntaxFactory.InvocationExpression(target, arguments), sleep.Parent, sleep);
        });
    }
}
