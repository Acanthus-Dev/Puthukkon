using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK094: Full dispose pattern without unmanaged resources → simple Dispose.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK094_DisposePatternAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK094)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var disposable = capabilities.GetType("System.IDisposable");
        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                if (type.TypeKind != TypeKind.Class || !type.AllInterfaces.Any(i => i.Is(disposable)) || type.BaseType?.SpecialType != SpecialType.System_Object)
                    return;

                var members = type.GetMembers();
                var finalizer = members.OfType<IMethodSymbol>().FirstOrDefault(m => m.MethodKind == MethodKind.Destructor);
                var disposeBool = members.OfType<IMethodSymbol>().FirstOrDefault(m => m is { Name: "Dispose", Parameters: { Length: 1 } p } && p[0].Type.SpecialType == SpecialType.System_Boolean);
                var superfluous = finalizer is not null && disposeBool is not null ? finalizer : type.IsSealed ? disposeBool : null;
                if (superfluous is null || members.OfType<IFieldSymbol>().Any(f => f.Type.TypeKind == TypeKind.Pointer || f.Type.SpecialType is SpecialType.System_IntPtr or SpecialType.System_UIntPtr)
                    || members.OfType<IMethodSymbol>().Any(m => m.IsExtern) || CallsNativeCode(type, c.CancellationToken))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(superfluous.Locations[0], null, [type.Name]));
            },
            SymbolKind.NamedType);
    }

    private static bool CallsNativeCode(INamedTypeSymbol type, CancellationToken ct) =>
        type.DeclaringSyntaxReferences.Any(r => r.GetSyntax(ct).DescendantTokens().Any(t => t.ValueText is "Marshal" or "NativeMethods" or "GCHandle" or "unsafe"));
}
