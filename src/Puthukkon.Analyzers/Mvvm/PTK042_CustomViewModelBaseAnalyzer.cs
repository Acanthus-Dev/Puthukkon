using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;
using Puthukkon.Core.Mvvm;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK042: hand-written view-model base class → <c>ObservableObject</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK042_CustomViewModelBaseAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK042)
{
    private static readonly string[] Helpers = ["OnPropertyChanged", "RaisePropertyChanged", "NotifyPropertyChanged", "SetProperty"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var suffix = capabilities.HasType(MvvmToolkit.ComponentModel + ".ObservableObject") ? Suffix.None : Suffix.AddPackage("CommunityToolkit.Mvvm");
        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                if (type.TypeKind != TypeKind.Class || type.IsSealed || type.IsStatic
                    || !MvvmToolkit.DeclaresNotifyPropertyChanged(type)
                    || !type.GetMembers("PropertyChanged").OfType<IEventSymbol>().Any())
                {
                    return;
                }

                var hasHelper = Helpers.SelectMany(h => type.GetMembers(h)).OfType<IMethodSymbol>()
                    .Any(m => m.DeclaredAccessibility is Accessibility.Protected or Accessibility.ProtectedOrInternal);
                if (hasHelper)
                    c.ReportDiagnostic(Finding(type.Locations[0], null, [type.Name, suffix]));
            },
            SymbolKind.NamedType);
    }
}
