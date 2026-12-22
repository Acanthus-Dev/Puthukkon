using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.IO;

/// <summary>Fixes PTK280: StreamReader + ReadToEnd → File.ReadAllText.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK280_ReaderBoilerplateCodeFix)), Shared]
public sealed class PTK280_ReaderBoilerplateCodeFix() : PuthukkonCodeFixProvider("PTK280", FixResources.PTK280_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var creation = node.FirstAncestorOrSelf<ObjectCreationExpressionSyntax>()!;
        var declaration = creation.FirstAncestorOrSelf<VariableDeclarationSyntax>()!;
        var owner = (StatementSyntax)declaration.Parent!;
        var siblings = SyntaxQueries.Siblings(owner);
        var next = owner is UsingStatementSyntax block ? SyntaxQueries.SingleStatement(block.Statement)! : siblings[siblings.IndexOf(owner) + 1];
        var call = next.DescendantNodes().OfType<InvocationExpressionSyntax>()
            .First(i => i.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ReadToEnd" or "ReadToEndAsync" } m && m.Expression is IdentifierNameSyntax id && id.Identifier.ValueText == declaration.Variables[0].Identifier.ValueText);

        var target = context.ImportedMember("System.IO", "File", SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!));
        var read = SyntaxFactory.InvocationExpression(target, creation.ArgumentList!.WithTrailingTrivia()).WithTriviaFrom(call);
        var statement = next.ReplaceNode(call, read);
        if (owner is UsingStatementSyntax)
        {
            context.Editor.ReplaceNode(owner, FixSyntax.KeepComments(statement, owner, next).Formatted());
        }
        else
        {
            context.Editor.ReplaceNode(next, statement.WithLeadingTrivia(FixSyntax.MergeLeading([owner, next])));
            context.Editor.RemoveNode(owner, SyntaxRemoveOptions.KeepNoTrivia);
        }
    }
}
