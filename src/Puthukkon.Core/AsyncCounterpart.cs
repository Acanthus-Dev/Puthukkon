using System.Linq;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Core;

/// <summary>The <c>XxxAsync</c> method that can replace a synchronous <c>Xxx</c> with the same arguments.</summary>
/// <param name="Name">Name of the asynchronous method.</param>
/// <param name="TakesToken">True when a <c>CancellationToken</c> can be added as the last argument.</param>
public sealed record AsyncCounterpart(string Name, bool TakesToken)
{
    /// <summary>
    /// Looks in the declaring type, its bases and interfaces for a method with the same parameters whose task returns
    /// what <paramref name="method"/> returns.
    /// </summary>
    public static AsyncCounterpart? Find(IMethodSymbol method)
    {
        var name = method.Name + "Async";
        var found = false;
        var takesToken = false;
        for (var type = method.ContainingType; type is not null; type = type.BaseType)
            Search(type);
        foreach (var contract in method.ContainingType.AllInterfaces)
            Search(contract);

        return found || takesToken ? new AsyncCounterpart(name, takesToken) : null;

        void Search(INamedTypeSymbol type)
        {
            foreach (var candidate in type.GetMembers(name).OfType<IMethodSymbol>())
            {
                if (candidate.IsStatic != method.IsStatic || candidate.IsGenericMethod || candidate.DeclaredAccessibility != Accessibility.Public
                    || candidate.HasAttribute("System", "ObsoleteAttribute") || !ReturnsTaskOf(candidate, method.ReturnType) || !StartsWithParameters(candidate, method))
                {
                    continue;
                }

                var rest = candidate.Parameters.Skip(method.Parameters.Length).ToList();
                if (rest.All(p => p.IsOptional))
                    found = true;
                if (rest.Count == 1 && rest[0].Type.IsNamed("System.Threading", "CancellationToken"))
                    takesToken = true;
            }
        }
    }

    private static bool ReturnsTaskOf(IMethodSymbol candidate, ITypeSymbol result) =>
        candidate.ReturnType.IsTaskLike() && candidate.ReturnType is INamedTypeSymbol task
        && (task.TypeArguments.Length == 0 ? result.SpecialType == SpecialType.System_Void : task.TypeArguments[0].Is(result));

    private static bool StartsWithParameters(IMethodSymbol candidate, IMethodSymbol method)
    {
        if (candidate.Parameters.Length < method.Parameters.Length)
            return false;

        for (var i = 0; i < method.Parameters.Length; i++)
        {
            if (!candidate.Parameters[i].Type.Is(method.Parameters[i].Type) || candidate.Parameters[i].RefKind != method.Parameters[i].RefKind)
                return false;
        }

        return true;
    }
}
