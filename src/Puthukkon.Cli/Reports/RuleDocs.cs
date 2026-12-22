namespace Puthukkon.Cli.Reports;

/// <summary>Rule pages from <c>docs/rules</c>, embedded so reports can show them offline.</summary>
internal static class RuleDocs
{
    /// <summary>The before / after example of a rule, or null when the page has none.</summary>
    public static string? Example(string ruleId)
    {
        using var stream = typeof(RuleDocs).Assembly.GetManifestResourceStream($"rules/{ruleId}.md");
        if (stream is null)
            return null;

        var lines = new StreamReader(stream).ReadToEnd().ReplaceLineEndings("\n").Split('\n');
        var section = lines.SkipWhile(l => l is not ("## How to fix" or "## Suggested replacement")).SkipWhile(l => !l.StartsWith("```", StringComparison.Ordinal)).Skip(1);
        var code = string.Join('\n', section.TakeWhile(l => !l.StartsWith("```", StringComparison.Ordinal)));
        return code.Length == 0 ? null : code;
    }
}
