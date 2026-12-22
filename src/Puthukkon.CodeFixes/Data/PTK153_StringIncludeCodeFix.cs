using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Data;

/// <summary>Fixes PTK153: Include("Nav") → Include(x =&gt; x.Nav).</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK153_StringIncludeCodeFix)), Shared]
public sealed class PTK153_StringIncludeCodeFix() : PuthukkonCodeFixProvider("PTK153", FixResources.PTK153_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var argument = node.FirstAncestorOrSelf<ArgumentSyntax>()!;
        var name = FixText.FreeLambdaName(context.Model, argument.SpanStart, "x");
        context.AddUsing(diagnostic.Properties[DiagnosticProperties.Extra]!);
        context.Editor.ReplaceNode(argument.Expression, SyntaxFactory.ParseExpression($"{name} => {name}.{diagnostic.Properties[DiagnosticProperties.Name]}").WithTriviaFrom(argument.Expression));
    }
}
