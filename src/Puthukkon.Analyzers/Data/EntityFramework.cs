using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>Types of EF6 and EF Core in one project, and queries over <c>DbSet</c>s.</summary>
internal sealed class EntityFramework
{
    private readonly ImmutableArray<INamedTypeSymbol> _contexts;
    private readonly ImmutableArray<INamedTypeSymbol> _sets;

    private EntityFramework(ImmutableArray<INamedTypeSymbol> contexts, ImmutableArray<INamedTypeSymbol> sets) => (_contexts, _sets) = (contexts, sets);

    /// <summary>Returns null when the project uses neither version.</summary>
    public static EntityFramework? TryCreate(CompilationCapabilities capabilities)
    {
        var contexts = Known(capabilities, "System.Data.Entity.DbContext", "Microsoft.EntityFrameworkCore.DbContext");
        return contexts.IsEmpty
            ? null
            : new EntityFramework(contexts, Known(capabilities, "System.Data.Entity.DbSet`1", "System.Data.Entity.IDbSet`1", "Microsoft.EntityFrameworkCore.DbSet`1"));
    }

    public bool IsContext(ITypeSymbol? type) => _contexts.Any(c => type.IsOrInherits(c));

    /// <summary>The LINQ calls from the <c>DbSet</c> to <paramref name="query"/>, outermost first, or null when it starts elsewhere.</summary>
    public List<string>? CallsOnDbSet(IOperation? query)
    {
        var names = new List<string>();
        for (var current = query?.Unwrapped(); current is not null;)
        {
            switch (current)
            {
                case IAwaitOperation awaited:
                    current = awaited.Operation.Unwrapped();
                    continue;
                case IInvocationOperation call:
                    if (_sets.Any(s => call.Type.IsOrInherits(s)) && call.TargetMethod.Name == "Set")
                        return names;
                    names.Add(call.TargetMethod.Name);
                    current = call.Receiver()?.Unwrapped();
                    continue;
                default:
                    return _sets.Any(s => current.Type.IsOrInherits(s)) ? names : null;
            }
        }

        return null;
    }

    private static ImmutableArray<INamedTypeSymbol> Known(CompilationCapabilities capabilities, params string[] names) =>
        names.Select(capabilities.GetType).OfType<INamedTypeSymbol>().ToImmutableArray();
}
