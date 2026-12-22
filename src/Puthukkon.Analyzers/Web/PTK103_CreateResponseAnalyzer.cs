using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK103: Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK103_CreateResponseAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK103)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Web.Http.ApiController") is not { } controller)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (Replacement(call) is not { } replacement || call.Syntax is not InvocationExpressionSyntax syntax || !IsReturned(syntax)
                    || !c.ContainingSymbol.ContainingType.IsOrInherits(controller)
                    || syntax.FirstAncestorOrSelf<SyntaxNode>(n => n is MethodDeclarationSyntax or AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax) is not MethodDeclarationSyntax method)
                {
                    return;
                }

                var canConvert = CanConvert(method, (IMethodSymbol)c.ContainingSymbol, call.SemanticModel!, c.CancellationToken);
                var canFix = canConvert && PuthukkonOptions.For(c.Options, syntax.SyntaxTree).IsAggressive;
                var suffix = canFix ? Suffix.None : canConvert ? Suffix.BehaviourNote : Suffix.NoFix("not every return in this action can be converted");
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canFix ? "ActionResult" : null, [replacement + "(...)", suffix]));
            },
            OperationKind.Invocation);
    }

    private static bool IsReturned(InvocationExpressionSyntax call) => call.Parent is ReturnStatementSyntax or ArrowExpressionClauseSyntax { Parent: MethodDeclarationSyntax };

    private static string? Replacement(IInvocationOperation call)
    {
        if (call.TargetMethod.Name != "CreateResponse" || call.Type?.Name != "HttpResponseMessage" || call.Arguments.ArgumentFor("statusCode") is not IFieldReferenceOperation { Field.Name: var status, Syntax: MemberAccessExpressionSyntax }
            || call.Receiver().ReferencedSymbol() is not IPropertySymbol { Name: "Request" })
        {
            return null;
        }

        var explicitArguments = ((InvocationExpressionSyntax)call.Syntax).ArgumentList.Arguments.Count;
        var hasValue = call.Arguments.ArgumentFor("value") is not null;
        return (status, explicitArguments) switch
        {
            ("OK", 1) or ("NotFound", 1) or ("BadRequest", 1) => status == "OK" ? "Ok" : status,
            ("OK", 2) when hasValue && call.TargetMethod.IsGenericMethod => "Ok",
            _ => null,
        };
    }

    private static bool CanConvert(MethodDeclarationSyntax method, IMethodSymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (symbol.HasFixedSignature() || symbol.ReturnType.Name != "HttpResponseMessage")
        {
            return false;
        }

        var returned = method.ExpressionBody is { } arrow
            ? [arrow.Expression]
            : method.DescendantNodes(n => n is not (AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax)).OfType<ReturnStatementSyntax>().Select(r => r.Expression).ToArray();
        return returned.All(e => e is InvocationExpressionSyntax i && model.GetOperation(i, ct) is IInvocationOperation call && Replacement(call) is not null);
    }
}
