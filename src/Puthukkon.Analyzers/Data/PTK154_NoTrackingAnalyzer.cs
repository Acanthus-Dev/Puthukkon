using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK154: Tracking queries in read-only code → AsNoTracking().</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK154_NoTrackingAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK154)
{
    private static readonly string[] ReadNames = ["Get", "List", "Search", "Load", "Find"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (EntityFramework.TryCreate(capabilities) is not { } entityFramework)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name is not ("ToList" or "ToListAsync" or "ToArray" or "ToArrayAsync")
                    || !ReadNames.Any(n => c.ContainingSymbol.Name.StartsWith(n, StringComparison.Ordinal))
                    || entityFramework.CallsOnDbSet(call.Receiver()) is not { } calls
                    || calls.Any(n => n is "Select" or "SelectMany" or "GroupBy" or "AsNoTracking" or "AsTracking" or "AsNoTrackingWithIdentityResolution")
                    || call.Syntax.FirstAncestorOrSelf<TypeDeclarationSyntax>()?.DescendantTokens().Any(t => t.ValueText is "SaveChanges" or "SaveChangesAsync") != false)
                {
                    return;
                }

                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [c.ContainingSymbol.Name]));
            },
            OperationKind.Invocation);
    }
}
