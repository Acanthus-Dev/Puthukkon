using System.Threading.Tasks;
using Puthukkon.Analyzers.Caching;

namespace Puthukkon.Analyzers.Tests.Caching;

public class PTK143Tests : HintTests<PTK143_MultiplexerPerCallAnalyzer>
{
    protected override string Positive =>
        """
        using StackExchange.Redis;
        class C { void M() { using var r = {|PTK143:ConnectionMultiplexer.Connect("a")|}; } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Redis);

    [Fact]
    public Task Shared_connections() => Check(
        """
        using System;
        using Microsoft.Extensions.DependencyInjection;
        using StackExchange.Redis;
        class C
        {
            private static readonly ConnectionMultiplexer Shared = ConnectionMultiplexer.Connect("a");
            private static readonly Lazy<ConnectionMultiplexer> Later = new(() => ConnectionMultiplexer.Connect("a"));
            private IConnectionMultiplexer _x;
            void M() => _x ??= ConnectionMultiplexer.Connect("a");
            IConnectionMultiplexer Create() { var r = ConnectionMultiplexer.Connect("a"); return r; }
            void Register(IServiceCollection s) => s.AddSingleton<IConnectionMultiplexer>(ConnectionMultiplexer.Connect("a"));
        }
        """,
        Stubs.With(Stubs.Redis));
}
