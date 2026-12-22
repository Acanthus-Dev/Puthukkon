using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK009: Changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK009_DefaultHeadersAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK009)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Net.Http.HttpClient") is not { } client)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var headers = (IPropertyReferenceOperation)c.Operation;
                if (headers.Property.Name != "DefaultRequestHeaders" || !headers.Property.ContainingType.Is(client) || !IsChanged(headers)
                    || c.ContainingSymbol is not IMethodSymbol { MethodKind: MethodKind.Ordinary }
                    || headers.Instance is not IMemberReferenceOperation { Member: var shared }
                    || !headers.Outermost().Descendants().OfType<IInvocationOperation>().Any(i => shared.Is(i.Instance.ReferencedSymbol()) && Sends(i.TargetMethod)))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(headers.Syntax.GetLocation(), null, [headers.Syntax.ToString()]));
            },
            OperationKind.PropertyReference);
    }

    private static bool Sends(IMethodSymbol method) =>
        method.Name.StartsWith("Get", StringComparison.Ordinal) || method.Name.StartsWith("Send", StringComparison.Ordinal)
        || method.Name is "PostAsync" or "PutAsync" or "PatchAsync" or "DeleteAsync";

    // x.DefaultRequestHeaders.Add(...), .Accept.Clear(), .Authorization = ...
    private static bool IsChanged(IPropertyReferenceOperation headers)
    {
        IOperation current = headers;
        while (current.Parent is IPropertyReferenceOperation next)
            current = next;

        return current.Parent switch
        {
            IInvocationOperation call => call.TargetMethod.Name is "Add" or "Remove" or "Clear" or "TryAddWithoutValidation" or "ParseAdd" or "TryParseAdd",
            ISimpleAssignmentOperation assignment => assignment.Target == current,
            _ => false,
        };
    }
}
