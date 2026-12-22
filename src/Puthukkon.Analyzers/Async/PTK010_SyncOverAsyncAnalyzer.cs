using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK010: blocking on a task → <c>await</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK010_SyncOverAsyncAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK010)
{
    private static readonly string[] TestAttributes = ["FactAttribute", "TheoryAttribute", "TestMethodAttribute", "TestAttribute", "TestCaseAttribute"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var entryPoint = capabilities.LanguageVersion < LanguageVersion.CSharp7_1 ? context.Compilation.GetEntryPoint(context.CancellationToken) : null;
        context.RegisterSyntaxNodeAction(c => Analyze(c, entryPoint), SyntaxKind.SimpleMemberAccessExpression);
    }

    private void Analyze(SyntaxNodeAnalysisContext context, IMethodSymbol? entryPoint)
    {
        var access = (MemberAccessExpressionSyntax)context.Node;
        if (!TryMatch(access, context, out var blocking, out var task, out var display))
            return;

        var (model, ct) = (context.SemanticModel, context.CancellationToken);
        if (CompletedTasks.IsKnownComplete(task, blocking, model, ct))
            return;
        if (blocking.FirstAncestorOrSelf<InvocationExpressionSyntax>(i => i.Expression is IdentifierNameSyntax { Identifier.ValueText: "nameof" }) is not null)
            return;

        var containing = model.GetEnclosingSymbol(blocking.SpanStart, ct) as IMethodSymbol;
        if (entryPoint is not null && entryPoint.Is(containing))
            return;

        var fix = FindFix(blocking, model, ct);
        var suffix = Suffix.None;
        if (fix is null)
            suffix = Suffix.NoFix("the method cannot safely become async");
        else if (PuthukkonOptions.For(context.Options, blocking.SyntaxTree).Mode == PuthukkonMode.Conservative)
            (fix, suffix) = (null, Suffix.BehaviourNote);

        var isTest = containing?.GetAttributes().Any(a => TestAttributes.Contains(a.AttributeClass?.Name)) == true;
        context.ReportDiagnostic(Finding(
            blocking.GetLocation(), fix, [display, suffix], isTest ? DiagnosticSeverity.Info : null));
    }

    private static string? FindFix(ExpressionSyntax blocking, SemanticModel model, System.Threading.CancellationToken ct)
    {
        if (!AsyncConversion.AwaitIsSafeAt(blocking, model, ct) || blocking.Parent is ConditionalAccessExpressionSyntax)
            return null;
        if (AsyncContext.IsInAsyncFunction(blocking))
            return "Await";

        return AsyncContext.EnclosingFunction(blocking) is MethodDeclarationSyntax method
            && AsyncConversion.CallersToAwait(method, model, ct) is not null
            ? "MakeAsync"
            : null;
    }

    private static bool TryMatch(
        MemberAccessExpressionSyntax access, SyntaxNodeAnalysisContext context, out ExpressionSyntax blocking, out ExpressionSyntax task, out string display)
    {
        (blocking, task, display) = (access, access.Expression, "");
        var name = access.Name.Identifier.ValueText;
        if (name is not ("Result" or "Wait" or "GetResult"))
            return false;

        var symbol = context.SemanticModel.GetSymbolInfo(access, context.CancellationToken).Symbol;
        switch (symbol)
        {
            case IPropertySymbol { Name: "Result" } when symbol.ContainingType.IsTaskLike():
                display = ".Result";
                return true;
            case IMethodSymbol { Name: "Wait", Parameters.IsEmpty: true } when symbol.ContainingType.IsTaskLike() && access.Parent is InvocationExpressionSyntax call:
                blocking = call;
                display = ".Wait()";
                return true;
            case IMethodSymbol { Name: "GetResult" } when symbol.IsInNamespace("System.Runtime.CompilerServices")
                && access.Parent is InvocationExpressionSyntax call
                && access.Expression is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "GetAwaiter" } getAwaiter }:
                blocking = call;
                task = getAwaiter.Expression;
                display = ".GetAwaiter().GetResult()";
                return IsAwaitableTask(context.SemanticModel.GetTypeInfo(task, context.CancellationToken).Type);
            default:
                return false;
        }
    }

    private static bool IsAwaitableTask(ITypeSymbol? type) =>
        type.IsTaskLike() || type is { Name: "ConfiguredTaskAwaitable" or "ConfiguredValueTaskAwaitable" };
}
