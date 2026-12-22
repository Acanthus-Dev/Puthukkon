using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Web;

/// <summary>PTK116: Hand-written throttling → AddRateLimiter.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK116_ManualThrottlingAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK116)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.AspNetCore.Builder.RateLimiterServiceCollectionExtensions") && !capabilities.HasType("Microsoft.AspNetCore.RateLimiting.RateLimiterOptions"))
            return;

        var controller = capabilities.GetType("Microsoft.AspNetCore.Mvc.ControllerBase");
        var response = capabilities.GetType("Microsoft.AspNetCore.Http.HttpResponse");
        context.RegisterOperationAction(
            c =>
            {
                var isThrottled = c.Operation switch
                {
                    IInvocationOperation { TargetMethod.Name: "StatusCode", Arguments: { Length: > 0 } arguments } call => call.TargetMethod.ContainingType.Is(controller) && Is429(arguments[0].Value),
                    ISimpleAssignmentOperation { Target: IPropertyReferenceOperation { Property.Name: "StatusCode" } target } assignment => target.Property.ContainingType.Is(response) && Is429(assignment.Value),
                    _ => false,
                };
                if (isThrottled)
                    c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, []));
            },
            OperationKind.Invocation, OperationKind.SimpleAssignment);
    }

    private static bool Is429(IOperation value) => value.ConstantValue is { HasValue: true, Value: 429 };
}
