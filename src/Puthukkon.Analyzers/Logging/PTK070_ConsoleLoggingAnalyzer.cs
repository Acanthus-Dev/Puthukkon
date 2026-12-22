using System.Collections.Generic;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK070: <c>Console</c> / <c>Debug</c> / <c>Trace</c> output → <c>ILogger</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK070_ConsoleLoggingAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK070)
{
    private static readonly HashSet<string> Methods = ["Write", "WriteLine", "WriteIf", "WriteLineIf", "Print", "TraceError", "TraceWarning", "TraceInformation"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.Extensions.Logging.ILogger"))
            return;

        var types = new HashSet<INamedTypeSymbol>(SymbolEqualityComparer.Default);
        foreach (var name in new[] { "System.Console", "System.Diagnostics.Debug", "System.Diagnostics.Trace" })
        {
            if (capabilities.GetType(name) is { } type)
                types.Add(type);
        }

        var entryPoint = context.Compilation.GetEntryPoint(context.CancellationToken);
        context.RegisterOperationAction(
            c =>
            {
                var method = ((IInvocationOperation)c.Operation).TargetMethod;
                if (!Methods.Contains(method.Name) || !types.Contains(method.ContainingType) || c.ContainingSymbol.Is(entryPoint))
                    return;

                // Local functions and lambdas of a top-level program are still the program.
                if (c.Operation.Syntax.FirstAncestorOrSelf<GlobalStatementSyntax>() is not null)
                    return;

                c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, [$"{method.ContainingType.Name}.{method.Name}"]));
            },
            OperationKind.Invocation);
    }
}
