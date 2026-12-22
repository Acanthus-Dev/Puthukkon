using System.Threading.Tasks;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK007Tests : HintTests<PTK007_UnescapedQueryAnalyzer>
{
    protected override string Positive =>
        """
        using System.Net.Http;
        class C { void M(HttpClient c, string n) { c.GetAsync($"ports?name={{|PTK007:n|}}&page=1"); } }
        """;

    [Fact]
    public Task Escaped_and_numeric() => Check(
        """
        using System;
        using System.Net.Http;
        class C
        {
            void M(HttpClient c, string n, int id)
            {
                c.GetAsync("a?b=" + {|PTK007:n|});
                c.GetAsync("a?b=1&c=" + {|PTK007:n|} + "&d=2");
                c.GetAsync("a?b=" + Uri.EscapeDataString(n));
                c.GetAsync($"a?b={id}");
                c.GetAsync($"a/{n}");
                Console.WriteLine($"a?b={n}");
            }
        }
        """);
}
