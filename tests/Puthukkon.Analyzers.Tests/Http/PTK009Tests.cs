using System.Threading.Tasks;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK009Tests : HintTests<PTK009_DefaultHeadersAnalyzer>
{
    protected override string Positive =>
        """
        using System.Net.Http;
        using System.Threading.Tasks;
        class C
        {
            private readonly HttpClient _client = new HttpClient();
            async Task M(string t)
            {
                {|PTK009:_client.DefaultRequestHeaders|}.Add("X-Id", t);
                {|PTK009:_client.DefaultRequestHeaders|}.Authorization = null;
                await _client.GetAsync("a");
            }
        }
        """;

    [Fact]
    public Task Setup_and_own_clients_are_fine() => Check(
        """
        using System.Net.Http;
        using System.Threading.Tasks;
        class C
        {
            private readonly HttpClient _client = new HttpClient();
            C() { _client.DefaultRequestHeaders.Add("a", "b"); _client.GetAsync("warmup"); }
            void Setup() => _client.DefaultRequestHeaders.Add("a", "b");
            async Task Own() { var c = new HttpClient(); c.DefaultRequestHeaders.Add("a", "b"); await c.GetAsync("a"); }
            async Task Read() { var n = _client.DefaultRequestHeaders.Accept.Count; await _client.GetAsync("a"); }
        }
        """);
}
