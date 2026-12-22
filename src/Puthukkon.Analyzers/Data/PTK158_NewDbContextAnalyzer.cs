using System;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK158: new MyDbContext() in services → injected context / IDbContextFactory.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK158_NewDbContextAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK158)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.Extensions.DependencyInjection.IServiceCollection") || EntityFramework.TryCreate(capabilities) is not { } entityFramework)
            return;

        var entryPoint = context.Compilation.GetEntryPoint(context.CancellationToken);
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!entityFramework.IsContext(creation.Type) || creation.IsInLambda() || c.ContainingSymbol.Is(entryPoint) || c.ContainingSymbol.ContainingType is not { } type
                    || type.Name.EndsWith("Factory", StringComparison.Ordinal) || type.Name.EndsWith("Tests", StringComparison.Ordinal) || type.Name.EndsWith("Fixture", StringComparison.Ordinal))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(CreationLocation(creation.Syntax), null, [creation.Type!.Name]));
            },
            OperationKind.ObjectCreation);
    }
}
