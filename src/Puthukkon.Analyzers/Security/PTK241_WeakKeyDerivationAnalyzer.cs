using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Security;

/// <summary>PTK241: Rfc2898DeriveBytes with SHA-1 → explicit SHA-256.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK241_WeakKeyDerivationAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK241)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var derive = capabilities.GetType("System.Security.Cryptography.Rfc2898DeriveBytes");
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!creation.Type.Is(derive) || creation.Constructor is not { } constructor || constructor.HasAttribute("System", "ObsoleteAttribute")
                    || constructor.Parameters.Any(p => p.Type.Name == "HashAlgorithmName"))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(CreationLocation(creation.Syntax), null, [constructor.Parameters.Any(p => p.Name == "iterations") ? "" : " with only 1000 iterations"]));
            },
            OperationKind.ObjectCreation);
    }
}
