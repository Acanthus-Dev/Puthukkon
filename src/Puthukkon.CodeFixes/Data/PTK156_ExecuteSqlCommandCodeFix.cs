using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Data;

/// <summary>Fixes PTK156: ExecuteSqlCommand → ExecuteSqlRaw / ExecuteSqlInterpolated.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK156_ExecuteSqlCommandCodeFix)), Shared]
public sealed class PTK156_ExecuteSqlCommandCodeFix() : PuthukkonCodeFixProvider("PTK156", FixResources.PTK156_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var name = node.FirstAncestorOrSelf<SimpleNameSyntax>()!;
        context.Editor.ReplaceNode(name, SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!).WithTriviaFrom(name));
    }
}
