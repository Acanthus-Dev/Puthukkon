using System;
using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Guards;

/// <summary>PTK021: manual empty-string guard → <c>ArgumentException.ThrowIfNullOrEmpty</c> / <c>ThrowIfNullOrWhiteSpace</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK021_EmptyStringGuardAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK021)
{
    // Texts of the framework helpers and of the common IDE templates: replacing them loses nothing.
    private static readonly HashSet<string> DefaultMessages = new(StringComparer.OrdinalIgnoreCase)
    {
        "The value cannot be an empty string",
        "The value cannot be an empty string or composed entirely of whitespace",
        "Value cannot be null or empty",
        "Value cannot be null or whitespace",
        "Value cannot be null or white space",
        "Value cannot be empty",
        "Argument is null or empty",
        "Argument is null or whitespace",
    };

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var hasEmpty = capabilities.HasMember("System.ArgumentException", "ThrowIfNullOrEmpty");
        var hasWhiteSpace = capabilities.HasMember("System.ArgumentException", "ThrowIfNullOrWhiteSpace");
        if (!hasEmpty && !hasWhiteSpace)
            return;

        var argument = capabilities.GetType("System.ArgumentException")!;
        var argumentNull = capabilities.GetType("System.ArgumentNullException")!;
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var statement = (IfStatementSyntax)c.Node;
                var isNullException = false;
                var guard = ThrowGuard.TryMatch(statement, argument, c.SemanticModel, c.CancellationToken);
                if (guard is null)
                {
                    guard = ThrowGuard.TryMatch(statement, argumentNull, c.SemanticModel, c.CancellationToken);
                    isNullException = true;
                }

                if (guard?.Condition is not InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 1 } args } check
                    || c.SemanticModel.GetSymbolInfo(check, c.CancellationToken).Symbol is not IMethodSymbol { ContainingType.SpecialType: SpecialType.System_String } method)
                {
                    return;
                }

                var helper = method.Name switch
                {
                    "IsNullOrEmpty" when hasEmpty => "ThrowIfNullOrEmpty",
                    "IsNullOrWhiteSpace" when hasWhiteSpace => "ThrowIfNullOrWhiteSpace",
                    _ => null,
                };
                var value = SyntaxQueries.Unwrap(args[0].Expression);
                if (helper is null || ThrowGuard.HelperArguments(value, guard.Exception) is not { } arguments)
                    return;

                var suffix = isNullException
                    ? Suffix.NoFix("an empty string would throw ArgumentException instead of ArgumentNullException")
                    : HasDefaultMessage(guard, c) ? Suffix.None : Suffix.CustomMessage;
                if (PuthukkonOptions.For(c.Options, statement.SyntaxTree).IsAggressive)
                    suffix = Suffix.None;

                c.ReportDiagnostic(Finding(
                    guard.Location,
                    suffix.Length == 0 ? "Statement" : null,
                    [helper, value.ToString(), suffix],
                    properties: [(DiagnosticProperties.Name, helper), (DiagnosticProperties.Extra, arguments)]));
            },
            SyntaxKind.IfStatement);
    }

    private static bool HasDefaultMessage(ThrowGuard guard, SyntaxNodeAnalysisContext context) =>
        ThrowGuard.Argument(guard.Exception, "message") is { } message
        && ThrowGuard.Argument(guard.Exception, "innerException") is null
        && context.SemanticModel.GetConstantValue(message, context.CancellationToken) is { HasValue: true, Value: string text }
        && DefaultMessages.Contains(text.Trim().TrimEnd('.'));
}
