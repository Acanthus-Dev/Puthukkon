using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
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
    /// The created object only lives as long as the method: not stored in a field or property, not returned, not
    /// created in a static constructor or the entry point. For things that should be shared, like clients and connections.
    /// </summary>
    public static bool CreatedPerCall(IOperation operation, RuleContext context) =>
        Lifetime.IsPerCall(operation, context.ContainingSymbol, context.EntryPoint);

    /// <summary>
    /// No enclosing operation of this kind passes the check, looking outwards up to the nearest lambda. For example
    /// "not inside another <c>ContinueWith</c>", so a chain is reported once.
    /// </summary>
    /// <param name="check">What the enclosing operation must not be.</param>
    public static Check<IOperation> NotInside<TOuter>(Check<TOuter> check)
        where TOuter : IOperation => (operation, context) =>
            !operation.Ancestors().TakeWhile(a => a is not IAnonymousFunctionOperation).OfType<TOuter>().Any(outer => check(outer, context));

    /// <summary>Not in the program's entry point (<c>Main</c>), where a program may set things up its own way.</summary>
    public static bool NotInEntryPoint(IOperation operation, RuleContext context) => !context.ContainingSymbol.Is(context.EntryPoint);

    /// <summary>Not in top-level statements, including their local functions and lambdas: those are still the program.</summary>
    public static bool NotInTopLevelStatements(IOperation operation, RuleContext context) =>
        operation.Syntax.FirstAncestorOrSelf<GlobalStatementSyntax>() is null;

    /// <summary>Not inside a lambda or anonymous method.</summary>
    public static bool NotInLambda(IOperation operation, RuleContext context) => !operation.IsInLambda();

    /// <summary>In a type whose name ends with none of the suffixes, e.g. not in factories or tests.</summary>
    /// <param name="suffixes">Name endings, compared exactly.</param>
    public static Check<IOperation> NotInTypeEndingWith(params string[] suffixes) => (_, context) =>
        context.ContainingSymbol.ContainingType is { } type && !suffixes.Any(s => type.Name.EndsWith(s, StringComparison.Ordinal));

    /// <summary>Inside a loop, and runs on every pass: no <c>if</c>, <c>?:</c> or <c>try</c> between it and the loop.</summary>
    public static bool InLoopUnconditionally(IOperation operation, RuleContext context) =>
        operation.IsInLoop() && !operation.Ancestors().TakeWhile(a => a is not ILoopOperation).Any(a => a is IConditionalOperation or ITryOperation);

    /// <summary>The containing method has no parameter of this type, e.g. it is not a DI registration method.</summary>
    /// <param name="metadataName">Metadata name of the type; missing in the project means the check passes.</param>
    public static Check<IOperation> NoParameterOfType(string metadataName) => (_, context) =>
        context.ContainingSymbol is not IMethodSymbol method
        || context.Capabilities.GetType(metadataName) is not { } type
        || !method.Parameters.Any(p => p.Type.Is(type));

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
    /// <summary>The property has this name and is declared on the rule's required type or a type derived from it.</summary>
    /// <param name="name">The property name.</param>
    public static Check<IPropertyReferenceOperation> NamedOnDerived(string name) => (operation, context) =>
        operation.Property.Name == name && operation.Property.ContainingType.IsOrInherits(context.RequiredType);

    /// <summary>The property is static.</summary>
    public static bool IsStatic(IPropertyReferenceOperation operation, RuleContext context) => operation.Property.IsStatic;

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

/// <summary>Checks on method calls.</summary>
public static class Call
{
    /// <summary>A call to one of the methods, whatever type declares it. Pair it with a check on the instance.</summary>
    /// <param name="names">Method names.</param>
    public static Check<IInvocationOperation> Named(params string[] names) => (operation, _) => Array.IndexOf(names, operation.TargetMethod.Name) >= 0;

    /// <summary>A call to one of the methods, declared on the rule's required type.</summary>
    /// <param name="names">Method names.</param>
    public static Check<IInvocationOperation> To(params string[] names) => (operation, context) =>
        Array.IndexOf(names, operation.TargetMethod.Name) >= 0 && operation.TargetMethod.ContainingType.Is(context.RequiredType);

    /// <summary>Like <see cref="To"/>, but the method may also be declared on a type derived from the required type.</summary>
    /// <param name="names">Method names.</param>
    public static Check<IInvocationOperation> ToOrDerived(params string[] names) => (operation, context) =>
        Array.IndexOf(names, operation.TargetMethod.Name) >= 0 && operation.TargetMethod.ContainingType.IsOrInherits(context.RequiredType);

    /// <summary>A call to one of the methods, declared on one of the types. Types missing in the project are skipped.</summary>
    /// <param name="types">Metadata names of the types.</param>
    /// <param name="names">Method names.</param>
    public static Check<IInvocationOperation> ToAnyOf(string[] types, params string[] names) => (operation, context) =>
        Array.IndexOf(names, operation.TargetMethod.Name) >= 0
        && types.Any(t => operation.TargetMethod.ContainingType.Is(context.Capabilities.GetType(t)));

    /// <summary>The call is written as <c>x.Method(...)</c>, so <see cref="Locations.MethodName"/> can point at the name.</summary>
    public static bool WrittenOnAnInstance(IInvocationOperation operation, RuleContext context) =>
        operation.Syntax is InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax };
}

/// <summary>Checks on <c>new T(...)</c>.</summary>
public static class Creation
{
    /// <summary>The created type is the rule's required type.</summary>
    public static bool OfRequiredType(IObjectCreationOperation operation, RuleContext context) =>
        operation.Type.Is(context.RequiredType);

    /// <summary>The constructor is not marked <c>[Obsolete]</c>, so the SDK does not warn already.</summary>
    public static bool ConstructorNotObsolete(IObjectCreationOperation operation, RuleContext context) =>
        operation.Constructor is { } constructor && !UsageMatcher.IsObsolete(constructor);
}

/// <summary>Where to report, for <see cref="CheckRule{T}.At"/>.</summary>
public static class Locations
{
    /// <summary>From <c>new</c> to the closing parenthesis, without a possibly long initializer.</summary>
    public static Location CreationSpan(IObjectCreationOperation operation) => PuthukkonAnalyzer.CreationSpan(operation.Syntax);

    /// <summary>The method name of <c>x.Method(...)</c>; use after <see cref="Call.WrittenOnAnInstance"/>.</summary>
    public static Location MethodName(IInvocationOperation operation) =>
        ((MemberAccessExpressionSyntax)((InvocationExpressionSyntax)operation.Syntax).Expression).Name.GetLocation();
}

/// <summary>Checks on declared methods, for <see cref="Rule.OnSymbol{T}"/>.</summary>
public static class Method
{
    /// <summary>An ordinary method: not a constructor, accessor, operator or local function.</summary>
    public static bool Ordinary(IMethodSymbol method, RuleContext context) => method.MethodKind == MethodKind.Ordinary;

    /// <summary>Part of the public API: a public method of a public type that does not override another.</summary>
    public static bool PublicApi(IMethodSymbol method, RuleContext context) =>
        method.DeclaredAccessibility == Accessibility.Public && method.ContainingType.DeclaredAccessibility == Accessibility.Public && !method.IsOverride;

    /// <summary>The method returns one of the types, directly or as <c>Task&lt;T&gt;</c> / <c>ValueTask&lt;T&gt;</c>.</summary>
    /// <param name="types">Metadata names of the types.</param>
    public static Check<IMethodSymbol> Returns(params string[] types) => (method, context) =>
        types.Any(t => ResultType(method).Is(context.Capabilities.GetType(t)));

    /// <summary>A parameter has the rule's required type.</summary>
    public static bool TakesRequiredType(IMethodSymbol method, RuleContext context) => method.Parameters.Any(p => p.Type.Is(context.RequiredType));

    /// <summary>What the method returns, without <c>Task&lt;T&gt;</c> / <c>ValueTask&lt;T&gt;</c>.</summary>
    public static ITypeSymbol ResultType(IMethodSymbol method) =>
        method.ReturnType.IsTaskLike() && method.ReturnType is INamedTypeSymbol { TypeArguments: { Length: 1 } result } ? result[0] : method.ReturnType;
}

/// <summary>Checks on declared types, for <see cref="Rule.OnSymbol{T}"/>.</summary>
public static class Class
{
    /// <summary>A field of the type has the rule's required type.</summary>
    public static bool HasFieldOfRequiredType(INamedTypeSymbol type, RuleContext context) =>
        type.GetMembers().OfType<IFieldSymbol>().Any(f => f.Type.Is(context.RequiredType));

    /// <summary>A field of the type has one of the types. Types missing in the project are skipped.</summary>
    /// <param name="types">Metadata names of the types.</param>
    public static Check<INamedTypeSymbol> HasFieldOfAnyType(params string[] types) => (type, context) =>
        type.GetMembers().OfType<IFieldSymbol>().Any(f => types.Any(t => f.Type.Is(context.Capabilities.GetType(t))));
}

/// <summary>Checks about Entity Framework 6 and Core. The rule must use <see cref="CheckRule{T}.RequiresEntityFramework"/>.</summary>
public static class Ef
{
    /// <summary>The method is called on a <c>DbContext</c>.</summary>
    public static bool CalledOnContext(IInvocationOperation operation, RuleContext context) =>
        context.EntityFramework?.IsContext(operation.Instance?.Type) == true;

    /// <summary>A <c>DbContext</c> is created with <c>new</c>.</summary>
    public static bool CreatesContext(IObjectCreationOperation operation, RuleContext context) =>
        context.EntityFramework?.IsContext(operation.Type) == true;
}
