using System.Collections.Immutable;

namespace Puthukkon.Core;

/// <summary>Severity as documented in the rules catalog.</summary>
/// <remarks>
/// Roslyn has no level between "suggestion" and "silent", so <see cref="Info"/> and <see cref="Suggestion"/> both map
/// to <c>DiagnosticSeverity.Info</c>. The CLI uses this enum to tell them apart.
/// </remarks>
public enum RuleSeverity
{
    Info,
    Suggestion,
    Warning,
}

/// <summary>What kind of fix a rule offers.</summary>
public enum FixKind
{
    /// <summary>The rule only reports; there is no code fix.</summary>
    Hint,

    /// <summary>The fix preserves behaviour and is offered in <c>standard</c> mode.</summary>
    Automatic,

    /// <summary>The fix has a behaviour note; it needs <c>aggressive</c> mode or a rule-specific option.</summary>
    BehaviourNote,
}

/// <summary>How much logic a rule needs. See <c>docs/11-rule-table.md</c>.</summary>
public enum RuleTier
{
    /// <summary>Tier 1: "API X is used". The APIs are listed in <c>rules.json</c>.</summary>
    Usage,

    /// <summary>Tier 1b: "API X is used, unless…", e.g. only when the replacement exists.</summary>
    UsageFilter,

    /// <summary>Tier 2: one starting point and a chain of conditions, built from shared checks.</summary>
    Checks,

    /// <summary>Tier 3: keeps state, combines several starting points or follows data flow. Has its own class.</summary>
    Complex,
}

/// <summary>Where the code of a rule lives.</summary>
public enum RuleImplementation
{
    /// <summary>Nothing but data: the <see cref="RuleMetadata.Usages"/> in <c>rules.json</c>.</summary>
    Json,

    /// <summary>A declaration in <c>CheckRules.cs</c>, built from shared checks.</summary>
    Checks,

    /// <summary>Its own analyzer class, <c>PTKnnn_NameAnalyzer</c>.</summary>
    Class,
}

/// <summary>Static description of a rule, read from <c>rules.json</c>: the single source of truth for analyzers, fixes, CLI and docs tests.</summary>
public sealed record RuleMetadata(
    string Id,
    string Category,
    string Title,
    RuleSeverity Severity,
    FixKind Fix,
    string Requires)
{
    /// <summary>How much logic the rule needs.</summary>
    public RuleTier Tier { get; init; } = RuleTier.Complex;

    /// <summary>Where the code of the rule lives.</summary>
    public RuleImplementation Implementation { get; init; } = RuleImplementation.Class;

    /// <summary>False for rules users have to turn on themselves.</summary>
    public bool EnabledByDefault { get; init; } = true;

    /// <summary>The APIs a <see cref="RuleImplementation.Json"/> rule looks for; empty for the others.</summary>
    public ImmutableArray<Usage> Usages { get; init; } = ImmutableArray<Usage>.Empty;

    /// <summary>True when the rule has a code fix (possibly only in some modes).</summary>
    public bool HasFix => Fix != FixKind.Hint;

    /// <summary>Weight of one finding in the modernization score.</summary>
    public double Weight => WeightOf(Severity);

    /// <summary>Documentation page of the rule.</summary>
    public string HelpLink => HelpLinks.For(Id);

    /// <summary>Weight of a finding with the given severity in the modernization score.</summary>
    public static double WeightOf(RuleSeverity severity) => severity switch
    {
        RuleSeverity.Warning => 3,
        RuleSeverity.Suggestion => 1,
        _ => 0.5,
    };
}
