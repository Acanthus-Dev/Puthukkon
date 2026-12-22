using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Analyzers.Tests;

/// <summary>Loads the source generators of the pinned CommunityToolkit.Mvvm package from the NuGet cache.</summary>
internal static class MvvmGenerators
{
    private static readonly Lazy<Type[]> Loaded = new(Load);

    public static IEnumerable<Type> Types => Loaded.Value;

    private static Type[] Load()
    {
        var path = typeof(MvvmGenerators).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "MvvmGenerators").Value!;
        return Assembly.LoadFrom(Path.GetFullPath(path)).GetTypes()
            .Where(t => !t.IsAbstract && t.GetConstructor(Type.EmptyTypes) is not null
                && (typeof(IIncrementalGenerator).IsAssignableFrom(t) || typeof(ISourceGenerator).IsAssignableFrom(t)))
            .ToArray();
    }
}
