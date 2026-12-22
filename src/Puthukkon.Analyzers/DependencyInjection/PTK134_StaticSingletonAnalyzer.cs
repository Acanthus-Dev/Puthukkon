using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK134: Static singleton Instance property → DI singleton registration.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK134_StaticSingletonAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK134)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Microsoft.Extensions.DependencyInjection.IServiceCollection"))
            return;

        context.RegisterSymbolAction(
            c =>
            {
                var type = (INamedTypeSymbol)c.Symbol;
                if (type.TypeKind != TypeKind.Class || type.IsAbstract || type.IsRecord || type.InstanceConstructors.Any(k => k.DeclaredAccessibility != Accessibility.Private)
                    || !type.GetMembers().OfType<IFieldSymbol>().Any(f => !f.IsStatic && !f.IsConst))
                {
                    return;
                }

                var instance = type.GetMembers().FirstOrDefault(m => m.IsStatic && m.Name is "Instance" or "Current" or "Default" && m.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal
                    && (m is IPropertySymbol p ? p.Type : (m as IFieldSymbol)?.Type).Is(type));
                if (instance is not null)
                    c.ReportDiagnostic(Finding(instance.Locations[0], null, [$"{type.Name}.{instance.Name}"]));
            },
            SymbolKind.NamedType);
    }
}
