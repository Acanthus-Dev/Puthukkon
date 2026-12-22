using System.Collections.Immutable;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Core;

/// <summary>How a type or member is used.</summary>
public enum UsageKind
{
    /// <summary><c>new T(...)</c>.</summary>
    New,

    /// <summary>A call of a method (extension methods included).</summary>
    Call,

    /// <summary>A read or write of a property or field.</summary>
    Member,

    /// <summary>A type that derives directly from a class or implements an interface itself.</summary>
    Derive,

    /// <summary>An attribute.</summary>
    Attribute,
}

/// <summary>A legacy API that a usage rule looks for, written in C# or in <c>rules.json</c>.</summary>
/// <param name="Kind">The kind of use.</param>
/// <param name="Type">Metadata name of the type.</param>
/// <param name="Members">Member names; empty for all.</param>
public sealed record Usage(UsageKind Kind, string Type, ImmutableArray<string> Members)
{
    /// <summary><c>new T(...)</c>.</summary>
    public static Usage New(string type) => new(UsageKind.New, type, ImmutableArray<string>.Empty);

    /// <summary>A call of one of the named methods; all methods when none are named.</summary>
    public static Usage Call(string type, params string[] members) => new(UsageKind.Call, type, ImmutableArray.Create(members));

    /// <summary>A read or write of one of the named properties or fields; <c>this[]</c> for the indexer.</summary>
    public static Usage Member(string type, params string[] members) => new(UsageKind.Member, type, ImmutableArray.Create(members));

    /// <summary>A class that derives from the type, or a class or struct that implements it.</summary>
    public static Usage Derive(string type) => new(UsageKind.Derive, type, ImmutableArray<string>.Empty);

    /// <summary>The attribute, on anything.</summary>
    public static Usage Attribute(string type) => new(UsageKind.Attribute, type, ImmutableArray<string>.Empty);

    /// <summary>True when the member is one of <see cref="Members"/>, or no members are named.</summary>
    public bool Matches(ISymbol member) => Members.IsEmpty || Members.Contains(member.Name);
}
