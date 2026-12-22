namespace Puthukkon.Cli.Model;

/// <summary>Assembles the report: scores first, then the severity and baseline filters.</summary>
internal static class ReportBuilder
{
    /// <summary>
    /// The score always counts every finding of the selected rules, so it does not depend on <c>--severity</c> or on the
    /// baseline.
    /// </summary>
    public static Report Build(
        string toolVersion,
        DateTimeOffset timestamp,
        string solution,
        string mode,
        IReadOnlyList<ProjectReport> projects,
        ReportSeverity minimum,
        BaselineFile? baseline)
    {
        var matcher = baseline is null ? null : new FindingMatcher(baseline.Findings);
        var suppressed = 0;
        var filtered = new List<ProjectReport>();
        foreach (var project in projects)
        {
            var kept = new List<Finding>();
            foreach (var finding in project.Findings)
            {
                if (matcher?.TryMatch(finding) == true)
                    suppressed++;
                else if (finding.Severity >= minimum)
                    kept.Add(finding);
            }

            filtered.Add(project with { Findings = kept });
        }

        var total = Scoring.Calculate(projects.Sum(p => p.Score.Lines), projects.SelectMany(p => p.Findings).Select(f => (f.RuleId, f.Severity)));
        return new Report(Report.CurrentSchemaVersion, toolVersion, timestamp, solution, mode, total, filtered, suppressed);
    }

    /// <summary>Adds new / fixed / remaining counts and the score trend.</summary>
    public static Report Compare(Report current, Report previous)
    {
        var matcher = new FindingMatcher(BaselineFile.From(previous.Findings).Findings);
        var added = new List<Finding>();
        var remaining = 0;
        foreach (var finding in current.Findings)
        {
            if (matcher.TryMatch(finding))
                remaining++;
            else
                added.Add(finding);
        }

        return current with
        {
            Comparison = new Comparison(
                added.Count,
                matcher.Unmatched,
                remaining,
                previous.Score.Value,
                Math.Round(current.Score.Value - previous.Score.Value, 1),
                previous.Timestamp,
                [.. added.Select(Locate)]),
        };
    }

    public static string Locate(Finding finding) => $"{finding.RuleId} {finding.File}:{finding.Line}:{finding.Column}";
}
