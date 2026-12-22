using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Puthukkon.Analyzers.Logging;
using Puthukkon.CodeFixes.Logging;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK070Tests : HintTests<PTK070_ConsoleLoggingAnalyzer>
{
    protected override string Positive => """
        using System;
        using System.Diagnostics;
        class C
        {
            void M(string s)
            {
                {|PTK070:Console.WriteLine("Cache refreshed")|};
                {|PTK070:Debug.WriteLine(s)|};
                {|PTK070:Trace.TraceError("x")|};
                {|PTK070:Trace.Write("x")|};
            }
        }
        """;

    [Fact]
    public Task Ignores_look_alikes() => Check("""
        using System;
        static class Out { public static void WriteLine(string s) { } }
        class C { void M() { Out.WriteLine(""); Console.ReadLine(); Console.Clear(); System.Diagnostics.Debug.Assert(true); } }
        """);

    [Fact]
    public Task Ignores_the_program_itself() => Check(
        "using System; Console.WriteLine(1); Local(); void Local() => Console.WriteLine(2);", new() { Output = OutputKind.ConsoleApplication });

    [Fact]
    public Task Silent_without_ILogger() => Check("class C { void M() => System.Console.WriteLine(); }", Target.Net472);

    [Fact]
    public Task Works_on_net472_with_package() => Check("class C { void M() => {|PTK070:System.Console.WriteLine()|}; }", Target.Net472Packages);
}

public class PTK071Tests : RuleTests<PTK071_FormattedLogMessageAnalyzer, PTK071_FormattedLogMessageCodeFix>
{
    protected override string Positive => Wrap("""_logger.LogInformation({|PTK071:$"Port {id} loaded"|});""");

    private static string Wrap(string body) => $$"""
        using System;
        using Microsoft.Extensions.Logging;
        class Port { public int Id { get; set; } public string Name { get; set; } = ""; public string GetName() => Name; }
        class C
        {
            private readonly ILogger<C> _logger = null!;
            private int _count = 0;
            void M(int id, Port port, Port? maybe, double ms, Exception ex)
            {
                {{body}}
            }
        }
        """;

    [Theory]
    [InlineData("""_logger.LogInformation({|PTK071:$"Port {port.Id} loaded in {ms:N2} ms"|});""",
        """_logger.LogInformation("Port {PortId} loaded in {Ms:N2} ms", port.Id, ms);""")]
    [InlineData("""_logger.LogError(ex, {|PTK071:"Port " + id + " failed: " + ex.Message|});""",
        """_logger.LogError(ex, "Port {Id} failed: {ExMessage}", id, ex.Message);""")]
    [InlineData("""_logger.LogDebug(new EventId(1), {|PTK071:$"{id,5} {id} {{raw}} \"q\" {_count}"|}); // tail""",
        """_logger.LogDebug(new EventId(1), "{Id,5} {Id2} {{raw}} \"q\" {Count}", id, id, _count); // tail""")]
    [InlineData("""_logger.LogWarning({|PTK071:$"{port.GetName()} {maybe?.Name} {id + 1} {(id > 1 ? 1 : 2)}"|});""",
        """_logger.LogWarning("{GetName} {MaybeName} {Value} {Value2}", port.GetName(), maybe?.Name, id + 1, id > 1 ? 1 : 2);""")]
    [InlineData("""_logger.Log(LogLevel.Trace, {|PTK071:@$"a\b {id}"|});""",
        """_logger.Log(LogLevel.Trace, "a\\b {Id}", id);""")]
    public Task Fixes_message(string before, string after) => Fix(Wrap(before), Wrap(after));

    [Fact]
    public Task Fix_all() => Fix(
        Wrap("""
            // one
                    _logger.LogInformation({|PTK071:$"a {id}"|});
                    LoggerExtensions.LogInformation(_logger, {|PTK071:$"b {id}"|}); // two
            """),
        Wrap("""
            // one
                    _logger.LogInformation("a {Id}", id);
                    LoggerExtensions.LogInformation(_logger, "b {Id}", id); // two
            """));

    [Fact]
    public Task Ignores_templates_and_constants() => Check(Wrap("""
        _logger.LogInformation("Port {Id}", id);
                _logger.LogInformation("a" + "b");
                _logger.LogInformation($"no holes");
                _logger.LogInformation(port.Name);
                _logger.LogInformation(port.Name + port.Name);
                Console.WriteLine($"Port {id}");
        """));

    [Fact]
    public Task Mixed_calls_get_a_hint() => Check(Wrap("""_logger.LogInformation({|PTK071:$"Port {id} {{Ms}}"|}, ms);"""));

    [Fact]
    public Task Silent_without_ILogger() => Check("class C { void LogInformation(string s) => LogInformation($\"{s}\"); }", Target.Net472);

    [Fact]
    public Task Works_on_net472_with_package() => Fix(
        "using Microsoft.Extensions.Logging; class C { void M(ILogger l, int id) => l.LogInformation({|PTK071:$\"Port {id}\"|}); }",
        "using Microsoft.Extensions.Logging; class C { void M(ILogger l, int id) => l.LogInformation(\"Port {Id}\", id); }",
        Target.Net472Packages);
}
