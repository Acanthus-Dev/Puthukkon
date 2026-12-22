using System.Threading.Tasks;
using Puthukkon.Analyzers.Config;

namespace Puthukkon.Analyzers.Tests.Config;

public class PTK033Tests : HintTests<PTK033_HardCodedSecretAnalyzer>
{
    protected override string Positive =>
        """
        class C { string s = {|PTK033:"Server=db;Database=Ports;User Id=app;Password=Harbour!42"|}; }
        """;

    [Fact]
    public Task Kinds_and_placeholders() => Check(
        """
        class C
        {
            string[] bad =
            {
                {|PTK033:"Data Source=.;Initial Catalog=Ports;Integrated Security=true"|},
                {|PTK033:"DefaultEndpointsProtocol=https;AccountName=a;AccountKey=abc123def456=="|},
                {|PTK033:"https://app:Harbour42@example.com/feed"|},
                {|PTK033:"-----BEGIN RSA PRIVATE KEY-----"|},
            };
            string[] good =
            {
                "Server={0};Password={1}", "Server=db;Password=***", "https://example.com/a?b=c", "a=b;c=d;password", "-----BEGIN CERTIFICATE-----",
                "https://example.com:8080/a@b", "Password=notserver;x=y",
            };
        }
        """);
}
