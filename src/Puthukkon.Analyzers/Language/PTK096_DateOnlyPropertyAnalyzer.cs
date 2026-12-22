using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK096: DateTime for pure dates → DateOnly.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK096_DateOnlyPropertyAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK096)
{
    private static readonly HashSet<string> DateNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "BirthDate", "DateOfBirth", "Birthday", "BirthDay", "HolidayDate", "DateOnly", "HireDate", "DateOfHire", "DateOfDeath",
    };

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.DateOnly"))
            return;

        context.RegisterSymbolAction(
            c =>
            {
                var property = (IPropertySymbol)c.Symbol;
                var type = property.Type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable ? nullable.TypeArguments[0] : property.Type;
                if (type.SpecialType == SpecialType.System_DateTime && !property.IsOverride && (DateNames.Contains(property.Name) || property.GetAttributes().Any(IsDate)))
                    c.ReportDiagnostic(Finding(property.Locations[0], null, [property.Name]));
            },
            SymbolKind.Property);
    }

    private static bool IsDate(AttributeData attribute) => attribute.AttributeClass?.Name switch
    {
        // DataType.Date == 2
        "DataTypeAttribute" => attribute.ConstructorArguments is { Length: 1 } arguments && arguments[0].Value is 2,
        "ColumnAttribute" => attribute.NamedArguments.Any(a => a.Key == "TypeName" && a.Value.Value is string name && name.Equals("date", StringComparison.OrdinalIgnoreCase)),
        _ => false,
    };
}
