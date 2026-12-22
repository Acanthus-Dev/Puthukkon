using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Puthukkon.Core.Mvvm;

/// <summary>Names and capability checks for CommunityToolkit.Mvvm.</summary>
public static class MvvmToolkit
{
    public const string ComponentModel = "CommunityToolkit.Mvvm.ComponentModel";
    public const string Input = "CommunityToolkit.Mvvm.Input";

    private const int CSharp14 = 1400; // Not in the enum of the pinned Roslyn version.

    private static readonly Version PreviewOnlyVersion = new(8, 4);
    private static readonly Version CSharp14Version = new(8, 4, 1);

    /// <summary>True when <c>[ObservableProperty]</c> can be used.</summary>
    public static bool HasObservableProperty(CompilationCapabilities capabilities) =>
        capabilities.HasType(ComponentModel + ".ObservablePropertyAttribute") && capabilities.LanguageVersion >= LanguageVersion.CSharp8;

    /// <summary>True when <c>[RelayCommand]</c> can be used.</summary>
    public static bool HasRelayCommand(CompilationCapabilities capabilities) =>
        capabilities.HasType(Input + ".RelayCommandAttribute") && capabilities.LanguageVersion >= LanguageVersion.CSharp8;

    /// <summary>
    /// True when <c>[ObservableProperty]</c> works on partial properties. The generated code uses the <c>field</c>
    /// keyword: toolkit 8.4.0 only emits it for <c>LangVersion=preview</c>, 8.4.1 and later also for C# 14.
    /// </summary>
    public static bool HasPartialProperties(CompilationCapabilities capabilities)
    {
        if (capabilities.GetType(ComponentModel + ".ObservablePropertyAttribute") is not { } attribute)
            return false;

        var version = FileVersion(attribute.ContainingAssembly);
        return capabilities.LanguageVersion == LanguageVersion.Preview
            ? version >= PreviewOnlyVersion
            : (int)capabilities.LanguageVersion >= CSharp14 && version >= CSharp14Version;
    }

    /// <summary>True when generated properties work in <paramref name="type"/> as it is.</summary>
    public static bool IsObservable(INamedTypeSymbol type)
    {
        for (var current = type; current is not null; current = current.BaseType)
        {
            if (current.IsNamed(ComponentModel, "ObservableObject")
                || current.HasAttribute(ComponentModel, "ObservableObjectAttribute")
                || current.HasAttribute(ComponentModel, "INotifyPropertyChangedAttribute"))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>True when the type itself lists <c>INotifyPropertyChanged</c>.</summary>
    public static bool DeclaresNotifyPropertyChanged(INamedTypeSymbol type)
    {
        foreach (var iface in type.Interfaces)
        {
            if (iface.IsNamed("System.ComponentModel", "INotifyPropertyChanged"))
                return true;
        }

        return false;
    }

    // All 8.4.x packages share one assembly version; only the file version tells them apart.
    private static Version FileVersion(IAssemblySymbol assembly)
    {
        foreach (var attribute in assembly.GetAttributes())
        {
            if (attribute.AttributeClass?.Name == "AssemblyFileVersionAttribute" && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is string text && Version.TryParse(text, out var version))
            {
                return version;
            }
        }

        return assembly.Identity.Version;
    }
}
