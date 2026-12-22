using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK135: (T)provider.GetService(typeof(T)) → GetService&lt;T&gt;() / GetRequiredService&lt;T&gt;().</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK135_GenericGetServiceAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK135)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions") || capabilities.GetType("System.IServiceProvider") is not { } provider)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var conversion = (IConversionOperation)c.Operation;
                if (conversion.IsImplicit || conversion.Syntax is not (CastExpressionSyntax or BinaryExpressionSyntax) || conversion.Type is not { IsReferenceType: true } type
                    || conversion.Operand.Unwrapped() is not IInvocationOperation { TargetMethod.Name: "GetService", Instance: { Type: var receiver }, Arguments: { Length: 1 } arguments } call
                    || !receiver.Is(provider) || call.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax }
                    || arguments[0].Value.Unwrapped() is not ITypeOfOperation service || !service.TypeOperand.Is(type))
                {
                    return;
                }

                var name = PuthukkonOptions.For(c.Options, conversion.Syntax.SyntaxTree).IsAggressive ? "GetRequiredService" : "GetService";
                c.ReportDiagnostic(Finding(conversion.Syntax.GetLocation(), "Generic", [$"{name}<{type.ToMinimalDisplayString(conversion.SemanticModel!, conversion.Syntax.SpanStart)}>()"],
                    properties: (DiagnosticProperties.Name, name)));
            },
            OperationKind.Conversion);
    }
}
