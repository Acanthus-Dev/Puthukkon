using System.Composition;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Performance;

/// <summary>Fixes PTK097: Stopwatch object for one measurement → GetTimestamp / GetElapsedTime.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK097_StopwatchObjectCodeFix)), Shared]
public sealed class PTK097_StopwatchObjectCodeFix() : PuthukkonCodeFixProvider("PTK097", FixResources.PTK097_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var declarator = call.FirstAncestorOrSelf<VariableDeclaratorSyntax>()!;
        var local = context.Model.GetDeclaredSymbol(declarator, context.CancellationToken)!;
        var name = FixText.FreeName(context.Model, declarator.SpanStart, "start");
        var stopwatch = (((MemberAccessExpressionSyntax)call.Expression).Expression).WithoutTrivia();
        var declaration = (VariableDeclarationSyntax)declarator.Parent!;

        context.Editor.ReplaceNode(declaration, declaration
            .WithType((declaration.Type.IsVar ? declaration.Type : SyntaxFactory.ParseTypeName("long")).WithTriviaFrom(declaration.Type))
            .WithVariables(SyntaxFactory.SingletonSeparatedList(declarator
                .WithIdentifier(SyntaxFactory.Identifier(name).WithTriviaFrom(declarator.Identifier))
                .WithInitializer(declarator.Initializer!.WithValue(SyntaxFactory.ParseExpression($"{stopwatch}.GetTimestamp()"))))));

        foreach (var use in SyntaxQueries.References(SyntaxQueries.MemberScope(declarator), local, context.Model, context.CancellationToken))
        {
            var access = (MemberAccessExpressionSyntax)use.Parent!;
            if (access.Name.Identifier.ValueText == "Stop")
            {
                var statement = access.FirstAncestorOrSelf<StatementSyntax>()!;
                if (statement.GetLeadingTrivia().Any(FixSyntax.IsComment) && SyntaxQueries.Siblings(statement) is var siblings && siblings.IndexOf(statement) + 1 is var next && next < siblings.Count)
                    context.Editor.ReplaceNode(siblings[next], (current, _) => current.WithLeadingTrivia(FixSyntax.MergeLeading([statement, siblings[next]])));
                context.Editor.RemoveNode(statement, SyntaxRemoveOptions.KeepNoTrivia);
                continue;
            }

            var elapsed = $"{stopwatch}.GetElapsedTime({name})";
            var replacement = SyntaxFactory.ParseExpression(access.Name.Identifier.ValueText == "Elapsed" ? elapsed : $"(long){elapsed}.TotalMilliseconds");
            if (replacement is CastExpressionSyntax && access.Parent is MemberAccessExpressionSyntax)
                replacement = SyntaxFactory.ParenthesizedExpression(replacement);
            context.Editor.ReplaceNode(access, replacement.WithTriviaFrom(access));
        }
    }
}
