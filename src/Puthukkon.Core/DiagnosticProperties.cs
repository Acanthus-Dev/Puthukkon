namespace Puthukkon.Core;

/// <summary>Keys used in <c>Diagnostic.Properties</c> to hand data from analyzers to code fixes and the CLI.</summary>
public static class DiagnosticProperties
{
    /// <summary>Name of the fix variant. Absent when no fix is offered for the occurrence.</summary>
    public const string Fix = "Fix";

    /// <summary>Configuration key read by the flagged code (PTK030, PTK031).</summary>
    public const string Key = "Key";

    /// <summary>Name the fix needs, e.g. a helper method or a parameter.</summary>
    public const string Name = "Name";

    /// <summary>Second, rule-specific value the fix needs.</summary>
    public const string Extra = "Extra";

    /// <summary>Present when this occurrence is only informational, e.g. because a package has to be added first.</summary>
    public const string Informational = "Informational";

    /// <summary>Present when the flagged code is a secret; it must not end up in reports or fingerprints.</summary>
    public const string Sensitive = "Sensitive";
}
