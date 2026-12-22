using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK104: Manual ModelState check → automatic validation by [ApiController].</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK104_ModelStateCheckAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK104)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.AspNetCore.Mvc.ControllerBase") is not { } controller || capabilities.GetType("Microsoft.AspNetCore.Mvc.ApiControllerAttribute") is not { } attribute)
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var check = (IfStatementSyntax)c.Node;
                if (check.Else is not null || check.Parent is not BlockSyntax { Parent: MethodDeclarationSyntax } block || block.Statements[0] != check
                    || SyntaxQueries.Unwrap(check.Condition) is not PrefixUnaryExpressionSyntax { Operand: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "IsValid" } isValid }
                    || !IsModelState(isValid.Expression)
                    || SyntaxQueries.SingleStatement(check.Statement) is not ReturnStatementSyntax { Expression: InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "BadRequest" } } result }
                    || result.ArgumentList.Arguments.Count != 1 || !IsModelState(result.ArgumentList.Arguments[0].Expression)
                    || c.ContainingSymbol?.ContainingType is not { } type || !type.IsOrInherits(controller))
                {
                    return;
                }

                var isApiController = HasAttribute(type.ContainingAssembly);
                for (var current = type; current is not null && !isApiController; current = current.BaseType)
                    isApiController = HasAttribute(current);
                c.ReportDiagnostic(Finding(
                    check.GetLocation(), isApiController ? "Remove" : null, [isApiController ? "; this check never fires" : "; add the attribute to '" + type.Name + "' and drop this check"]));

                bool IsModelState(ExpressionSyntax expression) =>
                    c.SemanticModel.GetSymbolInfo(expression, c.CancellationToken).Symbol is IPropertySymbol { Name: "ModelState" } property && property.ContainingType.Is(controller);
            },
            SyntaxKind.IfStatement);

        bool HasAttribute(ISymbol symbol) => symbol.GetAttributes().Any(a => a.AttributeClass.IsOrInherits(attribute));
    }
}
