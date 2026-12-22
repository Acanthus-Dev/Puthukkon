using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK156: ExecuteSqlCommand → ExecuteSqlRaw / ExecuteSqlInterpolated.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK156_ExecuteSqlCommandAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK156)
{
    private const string Core = "Microsoft.EntityFrameworkCore.RelationalDatabaseFacadeExtensions";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var core = capabilities.GetType(Core);
        var legacy = capabilities.GetType("System.Data.Entity.Database");
        if (core is null && legacy is null)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod.ReducedFrom ?? call.TargetMethod;
                if (method.Name is not ("ExecuteSqlCommand" or "ExecuteSqlCommandAsync") || call.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax access })
                    return;

                var isCore = method.ContainingType.Is(core);
                if (!isCore && !method.ContainingType.Is(legacy))
                    return;

                var isInterpolated = method.Parameters.Any(p => p.Type.IsNamed("System", "FormattableString"));
                var replacement = (isInterpolated ? "ExecuteSqlInterpolated" : "ExecuteSqlRaw") + (method.Name.EndsWith("Async", StringComparison.Ordinal) ? "Async" : "");
                var canFix = isCore && capabilities.HasMember(Core, replacement);
                c.ReportDiagnostic(Finding(
                    access.Name.GetLocation(), canFix ? "Rename" : null, [replacement, method.Name, canFix ? Suffix.None : Suffix.NoFix("it needs EF Core 3 or later")],
                    properties: (DiagnosticProperties.Name, replacement)));
            },
            OperationKind.Invocation);
    }
}
