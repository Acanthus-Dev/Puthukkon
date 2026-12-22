using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;
using Puthukkon.CodeFixes.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK097Tests : RuleTests<PTK097_StopwatchObjectAnalyzer, PTK097_StopwatchObjectCodeFix>
{
    protected override string Positive =>
        """
        using System.Diagnostics;
        class C { long M() { var w = {|PTK097:Stopwatch.StartNew()|}; return w.ElapsedMilliseconds; } }
        """;

    [Fact]
    public Task Uses_timestamps() => Fix(
        """
        using System;
        using System.Diagnostics;
        class C
        {
            void A()
            {
                var w = {|PTK097:Stopwatch.StartNew()|}; // go
                A();
                w.Stop();
                Console.WriteLine($"{w.ElapsedMilliseconds} ms");
            }
            void B()
            {
                Stopwatch w = {|PTK097:Stopwatch.StartNew()|};
                Console.WriteLine(w.Elapsed);
                Console.WriteLine(w.ElapsedMilliseconds.ToString());
            }
            void D()
            {
                var w = {|PTK097:Stopwatch.StartNew()|};
                w.Stop();
                A();
                Console.WriteLine(w.Elapsed);
            }
            void E() { var w = Stopwatch.StartNew(); w.Restart(); Console.WriteLine(w.Elapsed); }
        }
        """,
        """
        using System;
        using System.Diagnostics;
        class C
        {
            void A()
            {
                var start = Stopwatch.GetTimestamp(); // go
                A();
                Console.WriteLine($"{(long)Stopwatch.GetElapsedTime(start).TotalMilliseconds} ms");
            }
            void B()
            {
                long start = Stopwatch.GetTimestamp();
                Console.WriteLine(Stopwatch.GetElapsedTime(start));
                Console.WriteLine(((long)Stopwatch.GetElapsedTime(start).TotalMilliseconds).ToString());
            }
            void D()
            {
                var w = {|PTK097:Stopwatch.StartNew()|};
                w.Stop();
                A();
                Console.WriteLine(w.Elapsed);
            }
            void E() { var w = Stopwatch.StartNew(); w.Restart(); Console.WriteLine(w.Elapsed); }
        }
        """);
}
