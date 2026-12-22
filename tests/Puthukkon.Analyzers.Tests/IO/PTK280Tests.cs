using System.Threading.Tasks;
using Puthukkon.Analyzers.IO;
using Puthukkon.CodeFixes.IO;

namespace Puthukkon.Analyzers.Tests.IO;

public class PTK280Tests : RuleTests<PTK280_ReaderBoilerplateAnalyzer, PTK280_ReaderBoilerplateCodeFix>
{
    protected override string Positive =>
        """
        using System.IO;
        class C { string M(string p) { using (var r = {|PTK280:new StreamReader(p)|}) return r.ReadToEnd(); } }
        """;

    [Fact]
    public Task Reads_the_file() => Fix(
        """
        using System.IO;
        using System.Text;
        using System.Threading.Tasks;
        class C
        {
            string A(string p)
            {
                // config
                using (var r = {|PTK280:new StreamReader(p)|})
                {
                    return r.ReadToEnd().Trim();
                }
            }
            async Task<string> B(string p)
            {
                using var r = {|PTK280:new StreamReader(p, Encoding.UTF8)|};
                var text = await r.ReadToEndAsync();
                return text;
            }
            string D(string p) { using var r = new StreamReader(p); return r.ReadLine() + r.ReadToEnd(); }
            string E(Stream p) { using var r = new StreamReader(p); return r.ReadToEnd(); }
        }
        """,
        """
        using System.IO;
        using System.Text;
        using System.Threading.Tasks;
        class C
        {
            string A(string p)
            {
                // config
                return File.ReadAllText(p).Trim();
            }
            async Task<string> B(string p)
            {
                var text = await File.ReadAllTextAsync(p, Encoding.UTF8);
                return text;
            }
            string D(string p) { using var r = new StreamReader(p); return r.ReadLine() + r.ReadToEnd(); }
            string E(Stream p) { using var r = new StreamReader(p); return r.ReadToEnd(); }
        }
        """);
}
