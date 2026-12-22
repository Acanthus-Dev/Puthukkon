using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;
using Puthukkon.CodeFixes.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK144Tests : RuleTests<PTK144_SyncRedisAnalyzer, PTK144_SyncRedisCodeFix>
{
    protected override string Positive =>
        """
        using System.Threading.Tasks;
        using StackExchange.Redis;
        class C { async Task M(IDatabase d) { {|PTK144:d.StringGet("a")|}; await Task.Yield(); } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Redis);

    [Fact]
    public Task Awaits() => Fix(
        """
        using System.Threading.Tasks;
        using StackExchange.Redis;
        class C
        {
            async Task M(IDatabase d)
            {
                var n = {|PTK144:d.StringGet("a")|}.Length;
                if ({|PTK144:d.KeyDelete("a")|}) d.Local();
            }
            void Sync(IDatabase d) => d.StringGet("a");
        }
        """,
        """
        using System.Threading.Tasks;
        using StackExchange.Redis;
        class C
        {
            async Task M(IDatabase d)
            {
                var n = (await d.StringGetAsync("a")).Length;
                if (await d.KeyDeleteAsync("a")) d.Local();
            }
            void Sync(IDatabase d) => d.StringGet("a");
        }
        """,
        Stubs.With(Stubs.Redis));
}
