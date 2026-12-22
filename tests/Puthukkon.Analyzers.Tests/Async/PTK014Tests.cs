using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK014Tests : RuleTests<PTK014_WaitAllAnalyzer, PTK014_WaitAllCodeFix>
{
    protected override string Positive =>
        """
        using System.Threading.Tasks;
        class C { async Task M(Task a) { {|PTK014:Task.WaitAll(a)|}; await a; } }
        """;

    [Fact]
    public Task Awaits() => Fix(
        """
        using System.Threading.Tasks;
        class C
        {
            async Task M(Task a, Task[] all)
            {
                {|PTK014:Task.WaitAll(a, a)|}; // both
                {|PTK014:Task.WaitAny(all)|};
            }
        }
        """,
        """
        using System.Threading.Tasks;
        class C
        {
            async Task M(Task a, Task[] all)
            {
                await Task.WhenAll(a, a); // both
                await Task.WhenAny(all);
            }
        }
        """);

    [Fact]
    public Task Hints_and_sync_code() => Check(
        """
        using System;
        using System.Threading.Tasks;
        class C
        {
            void Sync(Task a) => Task.WaitAll(a);
            async Task M(Task a)
            {
                await a;
                {|PTK014:Task.WaitAll(new[] { a }, 500)|};
                var i = {|PTK014:Task.WaitAny(a)|};
                try { {|PTK014:Task.WaitAll(a)|}; } catch (AggregateException) { }
            }
        }
        """);
}
