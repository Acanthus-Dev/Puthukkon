using System;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Exceptions;

/// <summary>PTK301: logger.LogError(ex.Message) → logger.LogError(ex, "message").</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK301_LogExceptionMessageAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK301)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.Extensions.Logging.LoggerExtensions") is not { } logger)
            return;

        var exception = capabilities.GetType("System.Exception");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod.ReducedFrom ?? call.TargetMethod;
                if (!method.ContainingType.Is(logger) || !method.Name.StartsWith("Log", StringComparison.Ordinal) || method.Parameters.Any(p => p.Type.Is(exception))
                    || call.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax } syntax || syntax.ArgumentList.Arguments.Any(a => a.NameColon is not null)
                    || call.Arguments.ArgumentFor("message") is not { } message)
                {
                    return;
                }

                foreach (var clause in syntax.Ancestors().TakeWhile(a => a is not MemberDeclarationSyntax).OfType<CatchClauseSyntax>())
                {
                    if (clause.Declaration is not { Identifier.ValueText.Length: > 0 } declaration || call.SemanticModel!.GetDeclaredSymbol(declaration, c.CancellationToken) is not { } caught)
                        continue;

                    if (!call.Arguments.SelectMany(a => a.Value.DescendantsAndSelf()).Any(o => IsText(o, caught)))
                        continue;

                    c.ReportDiagnostic(Finding(
                        syntax.GetLocation(), IsText(message.Unwrapped(), caught) ? "Template" : "Insert", [method.Name], properties: (DiagnosticProperties.Name, declaration.Identifier.Text)));
                    return;
                }
            },
            OperationKind.Invocation);
    }

    // ex.Message, ex.ToString(), ex.StackTrace or ex itself as a template argument.
    private static bool IsText(IOperation operation, ISymbol caught) => operation switch
    {
        IPropertyReferenceOperation { Property.Name: "Message" or "StackTrace" } property => caught.Is(property.Instance.ReferencedSymbol()),
        IInvocationOperation { TargetMethod.Name: "ToString" } call => caught.Is(call.Instance.ReferencedSymbol()),
        ILocalReferenceOperation { Parent: IConversionOperation } local => caught.Is(local.Local),
        _ => false,
    };
}
