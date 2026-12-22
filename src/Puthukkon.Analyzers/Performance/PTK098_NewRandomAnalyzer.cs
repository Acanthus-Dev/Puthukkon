using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK098: new Random() → Random.Shared.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK098_NewRandomAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK098)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Random", "Shared"))
            return;

        var random = capabilities.GetType("System.Random");
        context.RegisterOperationAction(
            c =>
            {
                if (c.Operation is IObjectCreationOperation { Arguments.IsEmpty: true, Initializer: null } creation && creation.Type.Is(random) && !creation.IsDiscarded())
                    c.ReportDiagnostic(Finding(creation.Syntax.GetLocation(), "Shared", []));
            },
            OperationKind.ObjectCreation);
    }
}
