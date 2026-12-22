using System.Collections.Concurrent;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK047: Custom messenger / event aggregator → WeakReferenceMessenger.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK047_CustomMessengerAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK047)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        // Only client applications: services use a message bus for other reasons.
        var hasToolkit = capabilities.HasType("CommunityToolkit.Mvvm.Messaging.WeakReferenceMessenger");
        if (!hasToolkit && !capabilities.HasType("System.Windows.FrameworkElement"))
            return;

        var note = hasToolkit ? Suffix.None : Suffix.AddPackage("CommunityToolkit.Mvvm");
        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                var members = type.GetMembers();
                if (type.TypeKind == TypeKind.Class && members.OfType<IFieldSymbol>().Any(f => IsHandlerMap(f.Type))
                    && members.OfType<IMethodSymbol>().Any(m => m.Name is "Subscribe" or "Register") && members.OfType<IMethodSymbol>().Any(m => m.Name is "Publish" or "Send" or "Raise"))
                {
                    c.ReportDiagnostic(Finding(type.Locations[0], null, [type.Name, note]));
                }
            },
            SymbolKind.NamedType);
    }

    private static bool IsHandlerMap(ITypeSymbol type) =>
        type is INamedTypeSymbol { Name: "Dictionary" or "ConcurrentDictionary" or "IDictionary", TypeArguments: { Length: 2 } arguments } && arguments[0].IsNamed("System", "Type");
}
