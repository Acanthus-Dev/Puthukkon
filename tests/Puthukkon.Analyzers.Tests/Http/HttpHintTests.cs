using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK003Tests : HintTests<PTK003_HttpClientPerCallAnalyzer>
{
    protected override string Positive => """
        using System.Net.Http;
        using System.Threading.Tasks;
        class C
        {
            async Task<string> Using(string url) { using (var client = {|PTK003:new HttpClient()|}) { return await client.GetStringAsync(url); } }
            async Task<string> Declaration(string url) { using var client = {|PTK003:new HttpClient { MaxResponseContentBufferSize = 1 }|}; return await client.GetStringAsync(url); }
            Task<string> Inline(string url) => {|PTK003:new HttpClient()|}.GetStringAsync(url);
        }
        """;

    [Fact]
    public Task Ignores_long_lived_clients_and_factories() => Check("""
        using System;
        using System.Net.Http;
        using System.Threading.Tasks;
        class HttpClientLike { }
        class C
        {
            static readonly HttpClient Shared = new HttpClient();
            static readonly Lazy<HttpClient> Lazy = new(() => new HttpClient());
            private HttpClient _client;
            private HttpClient? _late;
            HttpClient Property { get; } = new HttpClient();
            public C() { _client = new HttpClient(); }
            HttpClient Create() { var c = new HttpClient(); c.Timeout = TimeSpan.FromSeconds(1); return c; }
            HttpClient Create2() => new HttpClient();
            HttpClient Get() => _late ??= new HttpClient();
            async Task M(HttpMessageHandler h) { using var c = new HttpClient(h, disposeHandler: false); await c.GetAsync("x"); _ = new HttpClientLike(); }
            Task Injected(HttpMessageHandler h) => Send(new HttpClient(h) { MaxResponseContentBufferSize = 1 });
            Task Send(HttpClient client) => client.GetAsync("x");
        }
        """);

    [Fact]
    public Task Entry_point_is_ignored() => Check(
        "using System.Net.Http; class P { static async System.Threading.Tasks.Task Main() { var c = new HttpClient(); await c.GetAsync(\"x\"); } }",
        new() { Output = OutputKind.ConsoleApplication });

    [Fact]
    public Task Advice_follows_the_option() => Check(
        "using System.Net.Http; class C { void M() { var c = new HttpClient(); c.CancelPendingRequests(); } }",
        new()
        {
            Config = ["puthukkon.http.prefer_factory = false"],
            Expected =
            [
                new DiagnosticResult("PTK003", DiagnosticSeverity.Warning).WithSpan("/0/Test0.cs", 1, 53, 1, 69)
                    .WithArguments("share one static instance with SocketsHttpHandler.PooledConnectionLifetime"),
            ],
        });

    [Fact]
    public Task Works_on_net472() => Check("using System.Net.Http; class C { void M() { var c = {|PTK003:new HttpClient()|}; c.Dispose(); } }", Target.Net472);
}

public class PTK004Tests : HintTests<PTK004_WebClientAnalyzer>
{
    protected override TestOptions Options => Target.Net472;

    protected override string Positive => """
        using System.Net;
        class C
        {
            string M(string url) => {|PTK004:new WebClient()|}.DownloadString(url);
            object N(string url) => {|PTK004:WebRequest.Create(url)|};
            object O(string url) => {|PTK004:WebRequest.CreateHttp(url)|};
            object P(string url) => (HttpWebRequest){|PTK004:HttpWebRequest.Create(url)|};
        }
        """;

    [Fact]
    public Task Silent_where_the_sdk_already_warns() => Check("""
        using System.Net;
        class C { object M(string url) => new WebClient(); object N(string url) => WebRequest.Create(url); }
        """);

    [Fact]
    public Task Ignores_look_alikes() => Check(
        "class WebClient { } static class WebRequest { public static object Create(string s) => s; } class C { object M() => new WebClient(); object N() => WebRequest.Create(\"\"); }",
        Target.Net472);
}

public class PTK005Tests : HintTests<PTK005_HttpRetryLoopAnalyzer>
{
    protected override string Positive => """
        using System.Net.Http;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task<string?> For(HttpClient client, string url)
            {
                {|PTK005:for|} (var i = 0; i < 3; i++)
                {
                    try { return await client.GetStringAsync(url); }
                    catch (HttpRequestException) { await Task.Delay(1000); }
                }
                return null;
            }
            void While(HttpClient client, string url)
            {
                {|PTK005:while|} (true)
                {
                    try { client.Send(new HttpRequestMessage()); break; }
                    catch { }
                    Thread.Sleep(10);
                }
            }
        }
        """;

    [Fact]
    public Task Ignores_polling_and_other_loops() => Check("""
        using System;
        using System.Net.Http;
        using System.Threading.Tasks;
        class C
        {
            async Task M(HttpClient client, string url)
            {
                while (true)
                {
                    try { Console.WriteLine(await client.GetStringAsync(url)); }
                    catch (HttpRequestException) { }
                    await Task.Delay(1000);
                }
            }
            async Task N(HttpClient client, string url)
            {
                for (var i = 0; i < 3; i++) { await client.GetStringAsync(url); await Task.Delay(1); }
                for (var i = 0; i < 3; i++) { try { Console.WriteLine(); return; } catch { await Task.Delay(1); } }
                for (var i = 0; i < 3; i++) { try { await client.GetStringAsync(url); return; } catch { } }
            }
        }
        """);

    [Fact]
    public Task Works_on_net472() => Check(
        "class C { async System.Threading.Tasks.Task M(System.Net.Http.HttpClient c) { {|PTK005:do|} { try { await c.GetAsync(\"x\"); return; } catch { System.Threading.Thread.Sleep(1); } } while (true); } }",
        Target.Net472);
}
