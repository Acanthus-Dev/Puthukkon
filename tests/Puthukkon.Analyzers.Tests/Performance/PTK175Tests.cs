using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;
using Puthukkon.CodeFixes.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK175Tests : RuleTests<PTK175_UrlBase64Analyzer, PTK175_UrlBase64CodeFix>
{
    protected override string Positive =>
        """
        using System;
        class C { string M(byte[] b) => {|PTK175:Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_')|}; }
        """;

    [Fact]
    public Task Encodes_directly() => Fix(
        """
        using System;
        class C
        {
            string A(byte[] b) => {|PTK175:Convert.ToBase64String(b).Replace("+", "-").Replace("/", "_").Replace("=", "")|}.Trim(); // id
            string B(byte[] b) => Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_');
        }
        """,
        """
        using System;
        using System.Buffers.Text;
        class C
        {
            string A(byte[] b) => Base64Url.EncodeToString(b).Trim(); // id
            string B(byte[] b) => Convert.ToBase64String(b).Replace('+', '-').Replace('/', '_');
        }
        """);
}
