using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK223: Delegate.BeginInvoke → Task.Run.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK223_DelegateBeginInvokeAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK223)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities) =>
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("BeginInvoke" or "EndInvoke") || call.TargetMethod.ContainingType.TypeKind != TypeKind.Delegate
                    || call.Syntax is not InvocationExpressionSyntax syntax)
                {
                    return;
                }

                var arguments = syntax.ArgumentList.Arguments;
                var canFix = call.TargetMethod.Name == "BeginInvoke" && syntax.Parent is ExpressionStatementSyntax && syntax.Expression is MemberAccessExpressionSyntax
                    && arguments.Count >= 2 && arguments.Skip(arguments.Count - 2).All(a => a.Expression.IsKind(SyntaxKind.NullLiteralExpression))
                    && IsStable(call.Instance) && call.Arguments.All(a => a.Parameter?.RefKind == RefKind.None && IsStable(a.Value));
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canFix ? "Run" : null, [call.TargetMethod.Name, canFix ? Suffix.None : Suffix.NoFix("the result or changing values are used")]));
            },
            OperationKind.Invocation);

    // The task reads the value later, so nothing may change it in between.
    private static bool IsStable(IOperation? value) => value?.Unwrapped() switch
    {
        ILiteralOperation or IDefaultValueOperation => true,
        IFieldReferenceOperation { Field.IsReadOnly: true, Instance: null or IInstanceReferenceOperation } => true,
        ILocalReferenceOperation local => !IsWritten(local, local.Local) && !local.Local.IsRef,
        IParameterReferenceOperation parameter => !IsWritten(parameter, parameter.Parameter) && parameter.Parameter.RefKind == RefKind.None,
        _ => false,
    };

    private static bool IsWritten(IOperation use, ISymbol variable) => use.Outermost().Descendants().Any(o => o switch
    {
        IAssignmentOperation assignment => variable.Is(assignment.Target.ReferencedSymbol()),
        IIncrementOrDecrementOperation change => variable.Is(change.Target.ReferencedSymbol()),
        IArgumentOperation { Parameter.RefKind: not RefKind.None } argument => variable.Is(argument.Value.ReferencedSymbol()),
        _ => false,
    });
}
