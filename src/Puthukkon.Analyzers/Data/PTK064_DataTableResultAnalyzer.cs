using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK064: DataSet / DataTable as return type → typed models.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK064_DataTableResultAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK064)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var set = capabilities.GetType("System.Data.DataSet");
        var table = capabilities.GetType("System.Data.DataTable");
        context.RegisterSymbolAction(
            c =>
            {
                var method = (IMethodSymbol)c.Symbol;
                var type = method.ReturnType.IsTaskLike() && method.ReturnType is INamedTypeSymbol { TypeArguments: { Length: 1 } result } ? result[0] : method.ReturnType;
                if (method.MethodKind == MethodKind.Ordinary && method.DeclaredAccessibility == Accessibility.Public && method.ContainingType.DeclaredAccessibility == Accessibility.Public
                    && !method.IsOverride && (type.Is(set) || type.Is(table)))
                {
                    c.ReportDiagnostic(Finding(method.Locations[0], null, [method.Name, type.Name]));
                }
            },
            SymbolKind.Method);
    }
}
