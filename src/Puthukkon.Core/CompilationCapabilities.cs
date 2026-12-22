using System.Collections.Concurrent;
using System.Runtime.CompilerServices;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Puthukkon.Core;

/// <summary>
/// Answers "can this project use API X / language version Y?" by looking at the actual compilation, never at the
/// target framework moniker (ADR-0003). Created once per compilation and cached.
/// </summary>
public sealed class CompilationCapabilities
{
    private static readonly ConditionalWeakTable<Compilation, CompilationCapabilities> Cache = new();

    private readonly ConcurrentDictionary<string, INamedTypeSymbol?> _types = new();

    private CompilationCapabilities(Compilation compilation)
    {
        Compilation = compilation;
        LanguageVersion = (compilation as CSharpCompilation)?.LanguageVersion ?? LanguageVersion.CSharp7_3;
    }

    /// <summary>The compilation the answers are about.</summary>
    public Compilation Compilation { get; }

    /// <summary>Effective C# language version.</summary>
    public LanguageVersion LanguageVersion { get; }

    /// <summary>Returns the cached instance for <paramref name="compilation"/>.</summary>
    public static CompilationCapabilities Create(Compilation compilation) =>
        Cache.GetValue(compilation, static c => new CompilationCapabilities(c));

    /// <summary>
    /// Finds an accessible type by metadata name. Unlike <c>GetTypeByMetadataName</c> this still answers when a polyfill
    /// package and the framework both define the type.
    /// </summary>
    public INamedTypeSymbol? GetType(string metadataName) => _types.GetOrAdd(metadataName, FindType);

    /// <summary>True when the type exists and is accessible.</summary>
    public bool HasType(string metadataName) => GetType(metadataName) is not null;

    /// <summary>True when the type exists and has an accessible member with this name.</summary>
    public bool HasMember(string typeMetadataName, string memberName)
    {
        if (GetType(typeMetadataName) is not { } type)
            return false;

        foreach (var member in type.GetMembers(memberName))
        {
            if (Compilation.IsSymbolAccessibleWithin(member, Compilation.Assembly))
                return true;
        }

        return false;
    }

    private INamedTypeSymbol? FindType(string metadataName)
    {
        var single = Compilation.GetTypeByMetadataName(metadataName);
        if (single is not null)
            return IsUsable(single) ? single : null;

        foreach (var candidate in Compilation.GetTypesByMetadataName(metadataName))
        {
            if (IsUsable(candidate))
                return candidate;
        }

        return null;
    }

    private bool IsUsable(INamedTypeSymbol type) => Compilation.IsSymbolAccessibleWithin(type, Compilation.Assembly);
}
