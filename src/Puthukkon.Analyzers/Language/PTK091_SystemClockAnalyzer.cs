using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK091: <c>DateTime.Now</c> in services → <c>TimeProvider</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK091_SystemClockAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK091)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.TimeProvider") is not { } timeProvider)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var property = ((IPropertyReferenceOperation)c.Operation).Property;
                if (property.Name is not ("Now" or "UtcNow" or "Today") || !property.IsStatic
                    || !(property.ContainingType.SpecialType == SpecialType.System_DateTime || property.ContainingType.IsNamed("System", "DateTimeOffset")))
                {
                    return;
                }

                var member = c.ContainingSymbol;
                if (member.IsStatic || member.ContainingType is not { TypeKind: TypeKind.Class, IsRecord: false } type
                    || !IsService(type) || type.IsOrInherits(timeProvider))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, [$"{property.ContainingType.Name}.{property.Name}"]));
            },
            OperationKind.PropertyReference);
    }

    // Injected dependencies, or an own interface, mean the class is built by a container.
    private static bool IsService(INamedTypeSymbol type) =>
        type.Interfaces.Any(i => !i.IsInNamespace("System"))
        || type.InstanceConstructors.Any(c => c.Parameters.Any(p => p.Type.TypeKind == TypeKind.Interface && !p.Type.IsInNamespace("System.Collections")));
}
