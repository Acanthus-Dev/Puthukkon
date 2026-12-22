using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Testing;

/// <summary>PTK191: MSTest asserts → xUnit asserts.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK191_MsTestAssertAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK191)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.VisualStudio.TestTools.UnitTesting.Assert") is not { } assert)
            return;

        var hasXunit = capabilities.HasType("Xunit.Assert");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (!call.TargetMethod.ContainingType.Is(assert) || Counterpart(call.TargetMethod.Name) is not { } counterpart || call.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax } syntax)
                    return;

                var (name, count) = counterpart;
                var isPlain = syntax.ArgumentList.Arguments.Count == count && syntax.ArgumentList.Arguments.All(a => a.NameColon is null);
                var reason = !hasXunit ? "xUnit is not referenced" : !isPlain ? "xUnit has no message or tolerance here" : null;
                c.ReportDiagnostic(Finding(syntax.GetLocation(), reason is null ? "Xunit" : null, [name, reason is null ? Suffix.None : Suffix.NoFix(reason)], properties: (DiagnosticProperties.Name, name)));
            },
            OperationKind.Invocation);
    }

    private static (string Name, int Arguments)? Counterpart(string method) => method switch
    {
        "AreEqual" => ("Equal", 2),
        "AreNotEqual" => ("NotEqual", 2),
        "AreSame" => ("Same", 2),
        "AreNotSame" => ("NotSame", 2),
        "IsTrue" => ("True", 1),
        "IsFalse" => ("False", 1),
        "IsNull" => ("Null", 1),
        "IsNotNull" => ("NotNull", 1),
        _ => null,
    };
}
