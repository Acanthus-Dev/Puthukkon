using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Table;

/// <summary>Checks about where an operation is and what happens to it. Each is tested once and shared by all rules.</summary>
public static class When
{
    /// <summary>The operation is in an ordinary method: not a constructor, property, operator or local function.</summary>
    public static bool InOrdinaryMethod(IOperation operation, RuleContext context) =>
        context.ContainingSymbol is IMethodSymbol { MethodKind: MethodKind.Ordinary };

    /// <summary>
    /// The value is changed: assigned, or one of the methods is called on it, also through nested properties
    /// (<c>x.Headers.Accept.Clear()</c>).
    /// </summary>
    /// <param name="mutatingMethods">Names of the methods that change the value.</param>
    public static Check<IOperation> Mutated(params string[] mutatingMethods) => (operation, _) =>
    {
        var current = operation;
        while (current.Parent is IPropertyReferenceOperation next)
            current = next;

        return current.Parent switch
        {
            IInvocationOperation call => Array.IndexOf(mutatingMethods, call.TargetMethod.Name) >= 0,
            ISimpleAssignmentOperation assignment => assignment.Target == current,
            _ => false,
        };
    };
}

/// <summary>Checks on property references.</summary>
public static class Property
{
    /// <summary>The property has this name and is declared on the rule's required type.</summary>
    /// <param name="name">The property name.</param>
    public static Check<IPropertyReferenceOperation> Named(string name) => (operation, context) =>
        operation.Property.Name == name && operation.Property.ContainingType.Is(context.RequiredType);
}

/// <summary>Checks that look at other uses of the same field or property.</summary>
public static class SameInstance
{
    /// <summary>
    /// The member is used on a field or property (not a local), and the same method also calls one of the methods on
    /// that field or property.
    /// </summary>
    /// <param name="method">Which calls count.</param>
    public static Check<IMemberReferenceOperation> AlsoCalls(Func<IMethodSymbol, bool> method) => (operation, _) =>
        operation.Instance is IMemberReferenceOperation { Member: var shared }
        && operation.Outermost().Descendants().OfType<IInvocationOperation>()
            .Any(i => shared.Is(i.Instance.ReferencedSymbol()) && method(i.TargetMethod));
}
