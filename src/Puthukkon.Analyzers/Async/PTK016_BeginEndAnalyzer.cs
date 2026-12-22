using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK016: BeginX / EndX → built-in async methods.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK016_BeginEndAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK016)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities) =>
        context.RegisterOperationAction(
            c =>
            {
                var method = ((IInvocationOperation)c.Operation).TargetMethod;
                if (!method.Name.StartsWith("Begin", StringComparison.Ordinal) || !method.ReturnType.IsNamed("System", "IAsyncResult"))
                    return;

                var name = method.Name.Substring("Begin".Length) + "Async";
                for (var type = method.ContainingType; type is not null; type = type.BaseType)
                {
                    if (type.GetMembers(name).OfType<IMethodSymbol>().Any(m => m.DeclaredAccessibility == Accessibility.Public && m.ReturnType.IsTaskLike()))
                    {
                        c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, [name, method.Name]));
                        return;
                    }
                }
            },
            OperationKind.Invocation);
}
