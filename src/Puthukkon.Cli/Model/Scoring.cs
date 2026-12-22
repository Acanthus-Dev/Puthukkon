using Puthukkon.Core;

namespace Puthukkon.Cli.Model;

/// <summary><c>100 × (1 − weightedFindings / (KLOC × baseline))</c>, clamped to 0..100.</summary>
internal static class Scoring
{
    /// <summary>
    /// Weighted findings per 1000 lines that bring the score to 0. Tuned on the sample solutions; changing it makes old
    /// scores incomparable.
    /// </summary>
    public const double Baseline = 50;

    public static Score Calculate(int lines, IEnumerable<(string RuleId, ReportSeverity Severity)> findings)
    {
        var weights = findings
            .GroupBy(f => RuleCatalog.Find(f.RuleId)?.Category ?? "Other")
            .OrderBy(g => g.Key, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Sum(f => f.Severity.Weight()));
        return Create(lines, weights.Values.Sum(), weights.ToDictionary(w => w.Key, w => Value(w.Value, lines)));
    }

    private static Score Create(int lines, double weight, Dictionary<string, double> categories) =>
        new(Value(weight, lines), weight, lines, categories);

    private static double Value(double weight, int lines)
    {
        if (weight == 0)
            return 100;

        var score = 100 * (1 - weight / (lines / 1000d * Baseline));
        return Math.Round(Math.Clamp(score, 0, 100), 1, MidpointRounding.AwayFromZero);
    }
}
