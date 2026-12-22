using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK092: Tuple&lt;T1, T2&gt; → value tuples.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK092_TupleClassAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK092)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.LanguageVersion < LanguageVersion.CSharp7 || !capabilities.HasType("System.ValueTuple`2"))
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var method = (MethodDeclarationSyntax)c.Node;
                if (method.ReturnType is not (GenericNameSyntax or QualifiedNameSyntax) || c.SemanticModel.GetDeclaredSymbol(method, c.CancellationToken) is not { } symbol
                    || !symbol.ReturnType.IsNamed("System", "Tuple") || symbol.HasFixedSignature() && symbol.IsOverride)
                {
                    return;
                }

                var canFix = CanFix(method, symbol, c.SemanticModel, c.CancellationToken);
                c.ReportDiagnostic(Finding(method.ReturnType.GetLocation(), canFix ? "ValueTuple" : null, [canFix ? Suffix.None : Suffix.NoFix("other code depends on the type")]));
            },
            SyntaxKind.MethodDeclaration);
    }

    private static bool CanFix(MethodDeclarationSyntax method, IMethodSymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (symbol is not { DeclaredAccessibility: Accessibility.Private, ReturnType: INamedTypeSymbol { TypeArguments.Length: >= 2 and < 8 } tuple } || symbol.HasFixedSignature()
            || symbol.IsGenericMethod || symbol.ContainingType.DeclaringSyntaxReferences.Length != 1 || TypeArguments(method) is null)
        {
            return false;
        }

        var returned = TupleReturns(method);
        if (returned.Count == 0 || !returned.All(r => Creation(r) is { } arguments && arguments.Count == tuple.TypeArguments.Length && model.GetSymbolInfo(r, ct).Symbol is IMethodSymbol { ContainingType.Name: "Tuple" }))
            return false;

        var outermost = method.Ancestors().OfType<TypeDeclarationSyntax>().Last();
        return SyntaxQueries.References(outermost, symbol, model, ct).All(r =>
        {
            ExpressionSyntax target = r.Parent is MemberAccessExpressionSyntax access && access.Name == r ? access : r;
            if (target.Parent is not InvocationExpressionSyntax call || call.Expression != target)
                return false;
            if (IsItem(call.Parent))
                return true;

            return call.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Type.IsVar: true } } declarator }
                && model.GetDeclaredSymbol(declarator, ct) is ILocalSymbol local && SyntaxQueries.References(SyntaxQueries.MemberScope(declarator), local, model, ct).All(u => IsItem(u.Parent));
        });
    }

    private static bool IsItem(SyntaxNode? parent) => parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: { Length: 5 } name } && name.StartsWith("Item", StringComparison.Ordinal);

    // Type arguments of the declared Tuple<...>.
    private static SeparatedSyntaxList<TypeSyntax>? TypeArguments(MethodDeclarationSyntax method) => method.ReturnType switch
    {
        GenericNameSyntax generic => generic.TypeArgumentList.Arguments,
        QualifiedNameSyntax { Right: GenericNameSyntax generic } => generic.TypeArgumentList.Arguments,
        _ => null,
    };

    // Includes returns the fix does not understand; the caller rejects those.
    private static List<ExpressionSyntax> TupleReturns(MethodDeclarationSyntax method)
    {
        if (method.ExpressionBody is { } arrow)
            return [arrow.Expression];

        return method.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Select(r => r.Expression!).ToList();
    }

    private static SeparatedSyntaxList<ArgumentSyntax>? Creation(ExpressionSyntax expression) => expression switch
    {
        InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Create" }, ArgumentList.Arguments: var arguments } => arguments,
        ObjectCreationExpressionSyntax { ArgumentList.Arguments: var arguments, Initializer: null } => arguments,
        _ => null,
    };
}
