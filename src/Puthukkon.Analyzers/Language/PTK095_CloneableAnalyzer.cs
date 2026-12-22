using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK095: ICloneable on data classes → record with with-expressions.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK095_CloneableAnalyzer() : UsageAnalyzer(Descriptors.PTK095, Usage.Derive("System.ICloneable"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) =>
        capabilities.LanguageVersion >= LanguageVersion.CSharp9 && capabilities.HasType("System.Runtime.CompilerServices.IsExternalInit");

    protected override bool Accepts(INamedTypeSymbol type, CompilationCapabilities capabilities) =>
        type is { TypeKind: TypeKind.Class, IsRecord: false, BaseType.SpecialType: SpecialType.System_Object } && type.GetMembers().OfType<IPropertySymbol>().Any()
        && type.GetMembers().All(m => m.IsImplicitlyDeclared || m switch
        {
            IPropertySymbol property => !property.IsStatic && type.GetMembers().OfType<IFieldSymbol>().Any(f => property.Is(f.AssociatedSymbol)),
            IFieldSymbol => false,
            IMethodSymbol method => method.MethodKind is MethodKind.Constructor or MethodKind.PropertyGet or MethodKind.PropertySet || method.Name.EndsWith("Clone", StringComparison.Ordinal),
            _ => false,
        });
}
