using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Core.Json;

/// <summary>How safely a model can move from Newtonsoft.Json to System.Text.Json.</summary>
public enum Portability
{
    /// <summary>Both libraries treat the model the same way.</summary>
    Portable,

    /// <summary>The default behaviour differs somewhere (enums, fields, abstract members, ...).</summary>
    NeedsReview,

    /// <summary>The model is written for Newtonsoft (attributes, JToken).</summary>
    NotPortable,
}

/// <summary>Inspects a model type for features Newtonsoft.Json and System.Text.Json handle differently.</summary>
public static class JsonPortability
{
    /// <summary>Classifies <paramref name="type"/> and everything reachable through its properties.</summary>
    /// <param name="type">The model type.</param>
    /// <param name="forRead">True for deserialization, which has stricter requirements.</param>
    public static Portability Of(ITypeSymbol type, bool forRead) =>
        Visit(type, forRead, new HashSet<ITypeSymbol>(SymbolEqualityComparer.Default));

    private static Portability Visit(ITypeSymbol type, bool forRead, HashSet<ITypeSymbol> seen)
    {
        if (type.TypeKind == TypeKind.Dynamic || type.IsInNamespace("Newtonsoft.Json"))
            return Portability.NotPortable;
        if (!seen.Add(type))
            return Portability.Portable;
        if (type is IArrayTypeSymbol array)
            return array.Rank == 1 ? Visit(array.ElementType, forRead, seen) : Portability.NeedsReview;
        if (type is not INamedTypeSymbol named)
            return Portability.NeedsReview;
        if (named.OriginalDefinition.SpecialType == SpecialType.System_Nullable_T)
            return Visit(named.TypeArguments[0], forRead, seen);
        if (type.TypeKind == TypeKind.Enum)
            return forRead ? Portability.NeedsReview : Portability.Portable; // Newtonsoft also reads names, STJ only numbers.
        if (IsScalar(type))
            return Portability.Portable;
        if (named.IsTupleType)
            return Portability.NeedsReview;
        if (type.IsInNamespace("System.Collections"))
            return VisitCollection(named, forRead, seen);
        if (type.TypeKind is not (TypeKind.Class or TypeKind.Struct) || type.IsAbstract || type.SpecialType == SpecialType.System_Object || type.IsInNamespace("System"))
            return Portability.NeedsReview;

        return VisitMembers(named, forRead, seen);
    }

    private static Portability VisitCollection(INamedTypeSymbol type, bool forRead, HashSet<ITypeSymbol> seen)
    {
        if (type.TypeArguments.IsEmpty)
            return Portability.NeedsReview;

        var result = Portability.Portable;
        foreach (var argument in type.TypeArguments)
            result = Max(result, Visit(argument, forRead, seen));
        return result;
    }

    private static Portability VisitMembers(INamedTypeSymbol type, bool forRead, HashSet<ITypeSymbol> seen)
    {
        var result = Portability.Portable;
        var constructor = ReadConstructor(type);
        if (forRead && constructor is null)
            result = Portability.NeedsReview;

        for (var current = type; current is not null && current.SpecialType is SpecialType.None; current = current.BaseType)
        {
            result = Max(result, Attributes(current));
            foreach (var member in current.GetMembers())
            {
                if (member.IsStatic || member.IsImplicitlyDeclared && member is not IPropertySymbol)
                    continue;

                switch (member)
                {
                    case IFieldSymbol { DeclaredAccessibility: Accessibility.Public }:
                        result = Max(result, Portability.NeedsReview);
                        break;
                    case IFieldSymbol field:
                        result = Max(result, Attributes(field));
                        break;
                    case IPropertySymbol { IsIndexer: false } property:
                        result = Max(result, Attributes(property));
                        if (property.DeclaredAccessibility != Accessibility.Public || property.Name == "EqualityContract")
                            break;
                        result = Max(result, Visit(property.Type, forRead, seen));
                        if (forRead && !IsReadable(property, constructor))
                            result = Max(result, Portability.NeedsReview);
                        break;
                }

                if (result == Portability.NotPortable)
                    return result;
            }
        }

        return result;
    }

    private static bool IsReadable(IPropertySymbol property, IMethodSymbol? constructor)
    {
        if (property.SetMethod is { } setter)
            return setter.DeclaredAccessibility == Accessibility.Public;

        var isParameter = constructor?.Parameters.Any(p => string.Equals(p.Name, property.Name, System.StringComparison.OrdinalIgnoreCase)) == true;
        // Computed scalars are ignored by both; get-only collections are filled by Newtonsoft only.
        return isParameter || IsScalar(property.Type);
    }

    private static IMethodSymbol? ReadConstructor(INamedTypeSymbol type)
    {
        var constructors = type.InstanceConstructors
            .Where(c => c.DeclaredAccessibility == Accessibility.Public && !(c.Parameters.Length == 1 && c.Parameters[0].Type.Is(type)))
            .ToList();
        return constructors.FirstOrDefault(c => c.Parameters.IsEmpty) ?? (constructors.Count == 1 ? constructors[0] : null);
    }

    private static Portability Attributes(ISymbol symbol)
    {
        foreach (var attribute in symbol.GetAttributes())
        {
            if (attribute.AttributeClass.IsInNamespace("Newtonsoft.Json") || attribute.AttributeClass.IsInNamespace("System.Runtime.Serialization"))
                return Portability.NotPortable;
            if (attribute.AttributeClass.IsInNamespace("System.Text.Json"))
                return Portability.NeedsReview; // Newtonsoft ignored it so far.
        }

        return Portability.Portable;
    }

    private static bool IsScalar(ITypeSymbol type) =>
        type.SpecialType is (>= SpecialType.System_Boolean and <= SpecialType.System_String) or SpecialType.System_DateTime
        || type.ContainingNamespace?.ToDisplayString() == "System"
            && type.Name is "Guid" or "DateTimeOffset" or "TimeSpan" or "Uri" or "DateOnly" or "TimeOnly" or "Version";

    private static Portability Max(Portability a, Portability b) => a > b ? a : b;
}
