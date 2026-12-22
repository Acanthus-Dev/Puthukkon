using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.Exceptions;

/// <summary>Fixes PTK303: Parse in try/catch → TryParse.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK303_ParseInTryCodeFix)), Shared]
public sealed class PTK303_ParseInTryCodeFix() : PuthukkonCodeFixProvider("PTK303", FixResources.PTK303_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var statement = node.FirstAncestorOrSelf<TryStatementSyntax>()!;
        var fallback = statement.Catches[0].Block.Statements[0];
        string code;
        if (diagnostic.Properties[DiagnosticProperties.Fix] == "Return")
        {
            var parse = (InvocationExpressionSyntax)((ReturnStatementSyntax)statement.Block.Statements[0]).Expression!;
            var name = FixText.FreeName(context.Model, statement.SpanStart, "value");
            code = $"return {Call(parse, "var " + name)} ? {name} : {((ReturnStatementSyntax)fallback).Expression};";
        }
        else
        {
            var assignment = (AssignmentExpressionSyntax)((ExpressionStatementSyntax)statement.Block.Statements[0]).Expression;
            code = $"if (!{Call((InvocationExpressionSyntax)assignment.Right, assignment.Left.WithoutTrivia().ToString())}) {fallback.WithoutTrivia()}";
        }

        context.Editor.ReplaceNode(statement, FixSyntax.KeepComments(SyntaxFactory.ParseStatement(code), statement).Formatted());
    }

    private static string Call(InvocationExpressionSyntax parse, string target)
    {
        var type = ((MemberAccessExpressionSyntax)parse.Expression).Expression.WithoutTrivia();
        return $"{type}.TryParse({parse.ArgumentList.Arguments[0]}, out {target})";
    }
}
