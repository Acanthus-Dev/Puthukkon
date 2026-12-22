using System;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Core;

/// <summary>Small symbol queries shared by the rules.</summary>
public static class SymbolExtensions
{
    /// <summary>Compares two symbols with the default comparer, treating null as "not equal".</summary>
    public static bool Is(this ISymbol? symbol, ISymbol? other) =>
        symbol is not null && other is not null && SymbolEqualityComparer.Default.Equals(symbol, other);

    /// <summary>True when <paramref name="type"/> is <paramref name="baseType"/>, derives from it or implements it.</summary>
    public static bool IsOrInherits(this ITypeSymbol? type, INamedTypeSymbol? baseType)
    {
        if (type is null || baseType is null)
            return false;

        for (ITypeSymbol? current = type; current is not null; current = current.BaseType)
        {
            if (current.OriginalDefinition.Is(baseType.OriginalDefinition))
                return true;
        }

        if (baseType.TypeKind == TypeKind.Interface)
        {
            foreach (var iface in type.AllInterfaces)
            {
                if (iface.OriginalDefinition.Is(baseType.OriginalDefinition))
                    return true;
            }
        }

        return false;
    }

    /// <summary>True when the symbol's namespace is <paramref name="ns"/> or nested in it.</summary>
    public static bool IsInNamespace(this ISymbol? symbol, string ns)
    {
        var name = symbol?.ContainingNamespace?.ToDisplayString();
        return name is not null && (name == ns || name.StartsWith(ns + ".", StringComparison.Ordinal));
    }

    /// <summary>True when the type is exactly the named type (generic arity ignored).</summary>
    public static bool IsNamed(this ITypeSymbol? type, string ns, string name) =>
        type is not null && type.Name == name && type.ContainingType is null
        && type.ContainingNamespace?.ToDisplayString() == ns;

    /// <summary>True for <c>Task</c>, <c>Task&lt;T&gt;</c>, <c>ValueTask</c> and <c>ValueTask&lt;T&gt;</c>.</summary>
    public static bool IsTaskLike(this ITypeSymbol? type) =>
        type.IsNamed("System.Threading.Tasks", "Task") || type.IsNamed("System.Threading.Tasks", "ValueTask");

    /// <summary>True when the method overrides a member or implements an interface member, so its signature is fixed.</summary>
    public static bool HasFixedSignature(this IMethodSymbol method)
    {
        if (method.IsOverride || method.IsVirtual || method.IsAbstract || !method.ExplicitInterfaceImplementations.IsEmpty)
            return true;

        if (method.ContainingType is not { } type)
            return false;

        foreach (var iface in type.AllInterfaces)
        {
            foreach (var member in iface.GetMembers(method.Name))
            {
                if (method.Is(type.FindImplementationForInterfaceMember(member)))
                    return true;
            }
        }

        return false;
    }

    /// <summary>True when the symbol carries an attribute whose class has this name and namespace.</summary>
    public static bool HasAttribute(this ISymbol symbol, string ns, string name)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass.IsNamed(ns, name))
                return true;
        }

        return false;
    }
}
