using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK177: OrderBy().First() / GroupBy().Select(First) → MinBy / MaxBy / DistinctBy.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK177_SortForOneAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK177)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Linq.Enumerable", "MinBy"))
            return;

        var enumerable = capabilities.GetType("System.Linq.Enumerable");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (!IsLinq(call) || call.Receiver()?.Unwrapped() is not IInvocationOperation inner || !IsLinq(inner) || inner.TargetMethod.Parameters.Length != 2
                    || call.Syntax is not InvocationExpressionSyntax || inner.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax })
                {
                    return;
                }

                var element = inner.TargetMethod.TypeArguments[0];
                var key = inner.TargetMethod.TypeArguments.Last();
                switch (inner.TargetMethod.Name, call.TargetMethod.Name)
                {
                    case ("OrderBy" or "OrderByDescending", "First" or "FirstOrDefault") when call.Arguments.Length == 1:
                        var name = inner.TargetMethod.Name == "OrderBy" ? "MinBy" : "MaxBy";
                        var reason = !IsNeverNull(key) ? "the key can be null"
                            : (call.TargetMethod.Name == "First") != IsNeverNull(element) ? "an empty sequence would behave differently"
                            : null;
                        Report(name, reason);
                        break;
                    case ("GroupBy", "Select") when call.Arguments.Length == 2 && TakesFirst(call.Arguments[1].Value):
                        Report("DistinctBy", null);
                        break;
                }

                void Report(string name, string? reason) => c.ReportDiagnostic(Finding(
                    call.Syntax.GetLocation(), reason is null ? "Direct" : null, [name, reason is null ? Suffix.None : Suffix.NoFix(reason)], properties: (DiagnosticProperties.Name, name)));
            },
            OperationKind.Invocation);

        bool IsLinq(IInvocationOperation call) => call.TargetMethod.IsExtensionMethod && call.TargetMethod.ContainingType.Is(enumerable);
    }

    private static bool IsNeverNull(ITypeSymbol type) => type.IsValueType && type.OriginalDefinition.SpecialType != SpecialType.System_Nullable_T;

    // g => g.First()
    private static bool TakesFirst(IOperation selector) =>
        selector.Unwrapped() is IDelegateCreationOperation { Target: IAnonymousFunctionOperation { Symbol.Parameters: { Length: 1 } parameters, Body.Operations: { Length: 1 } body } }
        && body[0] is IReturnOperation { ReturnedValue: IInvocationOperation { TargetMethod.Name: "First", Arguments: { Length: 1 } arguments } } && parameters[0].Is(arguments[0].Value.ReferencedSymbol());
}
