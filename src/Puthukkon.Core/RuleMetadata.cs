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

/// <summary>Static description of a rule: the single source of truth for analyzers, fixes, CLI and docs tests.</summary>
public sealed record RuleMetadata(
    string Id,
    string Category,
    string Title,
    RuleSeverity Severity,
    FixKind Fix,
    string Requires)
{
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
