using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK013: <c>Task.Factory.StartNew(delegate)</c> → <c>Task.Run(delegate)</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK013_StartNewAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK013)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Threading.Tasks.Task", "Run"))
            return;

        context.RegisterOperationAction(c => Analyze(c, capabilities), OperationKind.Invocation);
    }

    private void Analyze(OperationAnalysisContext context, CompilationCapabilities capabilities)
    {
        var call = (IInvocationOperation)context.Operation;
        if (call.TargetMethod.Name != "StartNew" || call.Arguments.Length != 1 || call.Syntax is not InvocationExpressionSyntax syntax
            || call.Instance is not IPropertyReferenceOperation { Property.Name: "Factory" } factory
            || !factory.Property.ContainingType.IsNamed("System.Threading.Tasks", "Task") || factory.Property.ContainingType.IsGenericType)
        {
            return;
        }

        // Func<Task> as delegate: StartNew returns Task<Task>, Task.Run unwraps it.
        var returnsTask = call.TargetMethod.TypeArguments.FirstOrDefault().IsTaskLike();
        string? fix;
        if (returnsTask)
            fix = AsyncVariant(syntax, call.SemanticModel!, context);
        else if (capabilities.LanguageVersion < LanguageVersion.CSharp7_3 && syntax.ArgumentList.Arguments[0].Expression is not AnonymousFunctionExpressionSyntax)
            fix = null; // Method groups are ambiguous between Action and Func overloads in old compilers.
        else
            fix = "Run";

        context.ReportDiagnostic(Finding(
            syntax.GetLocation(),
            fix,
            [returnsTask ? "; with an async delegate it returns Task<Task> and nobody waits for the work" : Suffix.None],
            returnsTask ? DiagnosticSeverity.Warning : null));
    }

    private static string? AsyncVariant(InvocationExpressionSyntax syntax, SemanticModel model, OperationAnalysisContext context)
    {
        switch (syntax.Parent)
        {
            case ExpressionStatementSyntax:
                return "Run";
            case AwaitExpressionSyntax { Parent: ExpressionStatementSyntax }:
                return "Run";
            case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Unwrap", Parent: InvocationExpressionSyntax unwrap }
                when model.GetSymbolInfo(unwrap, context.CancellationToken).Symbol is IMethodSymbol { ContainingType.Name: "TaskExtensions" }:
                return "Unwrap";
            default:
                return null;
        }
    }
}
