using System.Threading.Tasks;
using Puthukkon.Analyzers.Http;
using Puthukkon.CodeFixes.Http;

namespace Puthukkon.Analyzers.Tests.Http;

public class PTK008Tests : RuleTests<PTK008_AuthorizationHeaderAnalyzer, PTK008_AuthorizationHeaderCodeFix>
{
    protected override string Positive =>
        """
        using System.Net.Http;
        class C { void M(HttpRequestMessage r, string t) { {|PTK008:r.Headers.Add("Authorization", "Bearer " + t)|}; } }
        """;

    [Fact]
    public Task Sets_the_property() => Fix(
        """
        using System;
        using System.Net.Http;
        class C
        {
            void M(HttpRequestMessage r, HttpClient c, byte[] b, string t)
            {
                {|PTK008:r.Headers.Add("Authorization", "Basic " + Convert.ToBase64String(b))|}; // login
                {|PTK008:c.DefaultRequestHeaders.Add("Authorization", $"Bearer {t}")|};
                r.Headers.Add("Authorization", t);
                r.Headers.Add("X-Id", "Basic " + t);
            }
        }
        """,
        """
        using System;
        using System.Net.Http;
        using System.Net.Http.Headers;
        class C
        {
            void M(HttpRequestMessage r, HttpClient c, byte[] b, string t)
            {
                r.Headers.Authorization = new AuthenticationHeaderValue("Basic", Convert.ToBase64String(b)); // login
                c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", t);
                r.Headers.Add("Authorization", t);
                r.Headers.Add("X-Id", "Basic " + t);
            }
        }
        """);
}
