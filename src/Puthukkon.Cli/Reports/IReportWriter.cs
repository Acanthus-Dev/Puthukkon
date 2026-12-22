using System.Text.Json;
using Puthukkon.Cli.Model;

namespace Puthukkon.Cli.Reports;

/// <summary>Renders a report to a file in the output folder.</summary>
internal interface IReportWriter
{
    string FileName { get; }

    string Render(Report report);
}

internal static class ReportWriters
{
    public static readonly IReadOnlyList<string> Formats = ["console", "json", "sarif", "html"];

    public static IReportWriter For(string format) => format switch
    {
        "json" => new JsonReportWriter(),
        "sarif" => new SarifReportWriter(),
        "html" => new HtmlReportWriter(),
        _ => throw new ArgumentOutOfRangeException(nameof(format), format, null),
    };
}

internal sealed class JsonReportWriter : IReportWriter
{
    public string FileName => Report.FileName;

    public string Render(Report report) => JsonSerializer.Serialize(report, Report.Json) + "\n";
}
