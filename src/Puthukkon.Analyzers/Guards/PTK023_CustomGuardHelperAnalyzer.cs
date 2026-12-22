using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Guards;

/// <summary>PTK023: Custom Guard.NotNull helpers → built-in throw helpers.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK023_CustomGuardHelperAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK023)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.ArgumentNullException", "ThrowIfNull"))
            return;

        var argument = capabilities.GetType("System.ArgumentException")!;
        var argumentNull = capabilities.GetType("System.ArgumentNullException")!;
        var helpers = new ConcurrentDictionary<IMethodSymbol, (string Type, string Method)?>(SymbolEqualityComparer.Default);

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod.OriginalDefinition;
                if (!method.IsStatic || !method.ReturnsVoid || method.Parameters.Length != 2 || method.DeclaringSyntaxReferences.Length != 1
                    || call.Syntax is not InvocationExpressionSyntax { Parent: ExpressionStatementSyntax, ArgumentList.Arguments: { Count: 1 or 2 } arguments }
                    || arguments.Any(a => a.NameColon is not null))
                {
                    return;
                }

                if (helpers.GetOrAdd(method, m => Classify(m, context.Compilation, argument, argumentNull, c.CancellationToken)) is not { } helper
                    || !capabilities.HasMember("System." + helper.Type, helper.Method))
                {
                    return;
                }

                var value = arguments[0].Expression;
                if (call.Arguments[0].Value.Unwrapped().Type is not { IsReferenceType: true })
                    return;

                var text = value.ToString();
                if (arguments.Count == 2 && SyntaxQueries.NameArgument(arguments[1].Expression) != text)
                    text += ", " + arguments[1].Expression;
                c.ReportDiagnostic(Finding(
                    call.Syntax.GetLocation(), "Statement", [helper.Type, helper.Method, $"{method.ContainingType.Name}.{method.Name}"],
                    properties: [(DiagnosticProperties.Name, helper.Method), (DiagnosticProperties.Extra, text), (DiagnosticProperties.Key, helper.Type)]));
            },
            OperationKind.Invocation);
    }

    // The helper must do exactly what the built-in one does: one guard on the first parameter, named by the second.
    private static (string Type, string Method)? Classify(
        IMethodSymbol method, Compilation compilation, INamedTypeSymbol argument, INamedTypeSymbol argumentNull, CancellationToken ct)
    {
        if (method.DeclaringSyntaxReferences[0].GetSyntax(ct) is not MethodDeclarationSyntax { Body.Statements: { Count: 1 } body } || body[0] is not IfStatementSyntax guard
            || method.Parameters[1].Type.SpecialType != SpecialType.System_String)
        {
            return null;
        }

#pragma warning disable RS1030 // The helper can be in another file; the result is cached per method.
        var model = compilation.GetSemanticModel(guard.SyntaxTree);
#pragma warning restore RS1030
        if (ThrowGuard.TryMatch(guard, argumentNull, model, ct) is { } nullGuard)
        {
            return ThrowGuard.NullCheckedValue(nullGuard.Condition, model, ct) is { } value && IsParameter(value, 0) && NamesParameter(nullGuard.Exception)
                ? ("ArgumentNullException", "ThrowIfNull")
                : null;
        }

        if (ThrowGuard.TryMatch(guard, argument, model, ct) is { } textGuard && ThrowGuard.Argument(textGuard.Exception, "message") is null
            && textGuard.Condition is InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 1 } checkedValue } check && IsParameter(checkedValue[0].Expression, 0)
            && model.GetSymbolInfo(check, ct).Symbol is IMethodSymbol { ContainingType.SpecialType: SpecialType.System_String } test && NamesParameter(textGuard.Exception))
        {
            return test.Name switch
            {
                "IsNullOrEmpty" => ("ArgumentException", "ThrowIfNullOrEmpty"),
                "IsNullOrWhiteSpace" => ("ArgumentException", "ThrowIfNullOrWhiteSpace"),
                _ => null,
            };
        }

        return null;

        bool IsParameter(ExpressionSyntax expression, int index) => model.GetSymbolInfo(expression, ct).Symbol.Is(method.Parameters[index]);

        bool NamesParameter(IObjectCreationOperation exception) =>
            ThrowGuard.Argument(exception, "paramName") is { } name && IsParameter(name, 1) && ThrowGuard.Argument(exception, "message") is null;
    }
}
