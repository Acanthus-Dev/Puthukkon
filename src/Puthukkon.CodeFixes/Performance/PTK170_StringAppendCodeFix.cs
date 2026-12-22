using System.Composition;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Performance;

/// <summary>Fixes PTK170: string += in loops → StringBuilder.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK170_StringAppendCodeFix)), Shared]
public sealed class PTK170_StringAppendCodeFix() : PuthukkonCodeFixProvider("PTK170", FixResources.PTK170_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        // The variable changes its type, so all uses change together.
        var local = context.Model.GetSymbolInfo(node.FirstAncestorOrSelf<AssignmentExpressionSyntax>()!.Left, context.CancellationToken).Symbol!;
        var declarator = (VariableDeclaratorSyntax)local.DeclaringSyntaxReferences[0].GetSyntax(context.CancellationToken);
        if (!context.Once(declarator))
            return;

        var declaration = (VariableDeclarationSyntax)declarator.Parent!;
        var builder = context.TypeName("System.Text", "StringBuilder");
        if (!declaration.Type.IsVar)
            context.Editor.ReplaceNode(declaration.Type, builder.WithTriviaFrom(declaration.Type));
        context.Editor.ReplaceNode(declarator.Initializer!.Value, SyntaxFactory.ObjectCreationExpression(builder, SyntaxFactory.ArgumentList(), null)
            .WithNewKeyword(SyntaxFactory.Token(SyntaxKind.NewKeyword).WithTrailingTrivia(SyntaxFactory.Space)).WithTriviaFrom(declarator.Initializer.Value));

        foreach (var use in SyntaxQueries.References(SyntaxQueries.MemberScope(declarator), local, context.Model, context.CancellationToken).ToList())
        {
            if (use.Parent is AssignmentExpressionSyntax assignment && assignment.Left == use)
            {
                context.Editor.ReplaceNode(assignment, (current, _) =>
                {
                    var value = ((AssignmentExpressionSyntax)current).Right;
                    return SyntaxFactory.InvocationExpression(Member(use, "Append"), FixSyntax.Arguments(value)).WithTriviaFrom(assignment);
                });
            }
            else
            {
                ExpressionSyntax text = SyntaxFactory.InvocationExpression(Member(use, "ToString"));
                context.Editor.ReplaceNode(use, text.WithTriviaFrom(use));
            }
        }
    }

    private static MemberAccessExpressionSyntax Member(IdentifierNameSyntax variable, string name) =>
        SyntaxFactory.MemberAccessExpression(SyntaxKind.SimpleMemberAccessExpression, variable.WithoutTrivia(), SyntaxFactory.IdentifierName(name));
}
