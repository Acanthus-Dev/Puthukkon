using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Security;

/// <summary>PTK240: Fast hashes for passwords → PBKDF2 / Identity password hasher.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK240_PasswordHashAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK240)
{
    private static readonly string[] Names = ["MD5", "SHA1", "SHA256", "SHA384", "SHA512"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var algorithms = Names.Select(n => capabilities.GetType("System.Security.Cryptography." + n)).OfType<INamedTypeSymbol>().ToList();
        context.RegisterOperationAction(
            c =>
            {
                var type = c.Operation switch
                {
                    IInvocationOperation { TargetMethod: { IsStatic: true, Name: "Create" or "HashData" or "HashDataAsync" } method } => method.ContainingType,
                    IObjectCreationOperation creation => creation.Type,
                    _ => null,
                };
                if (algorithms.FirstOrDefault(a => type.IsOrInherits(a)) is { } algorithm && c.ContainingSymbol is IMethodSymbol containing
                    && (MentionsPassword(containing.Name) || containing.Parameters.Any(p => MentionsPassword(p.Name))))
                {
                    c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, [algorithm.Name]));
                }
            },
            OperationKind.Invocation, OperationKind.ObjectCreation);
    }

    private static bool MentionsPassword(string name) =>
        name.IndexOf("password", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("passwd", StringComparison.OrdinalIgnoreCase) >= 0 || name.IndexOf("pwd", StringComparison.OrdinalIgnoreCase) >= 0;
}
