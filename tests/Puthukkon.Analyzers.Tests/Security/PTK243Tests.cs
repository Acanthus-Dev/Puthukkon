using System.Threading.Tasks;
using Puthukkon.Analyzers.Security;

namespace Puthukkon.Analyzers.Tests.Security;

public class PTK243Tests : HintTests<PTK243_CertificatePasswordAnalyzer>
{
    protected override string Positive =>
        """
        using System.Security.Cryptography.X509Certificates;
        class C
        {
            const string Secret = "Harbour!42";
            object a = X509CertificateLoader.LoadPkcs12FromFile("a.pfx", {|PTK243:"Harbour!42"|});
            object b = X509CertificateLoader.LoadPkcs12FromFile("a.pfx", {|PTK243:Secret|});
            object M(string password) => X509CertificateLoader.LoadPkcs12FromFile("a.pfx", password) ?? X509CertificateLoader.LoadPkcs12FromFile("a.pfx", "");
        }
        """;

    [Fact]
    public Task Constructor_on_net472() => Check(
        """
        using System.Security.Cryptography.X509Certificates;
        class C { object a = new X509Certificate2("a.pfx", {|PTK243:"Harbour!42"|}); object b = new X509Certificate2("a.pfx"); }
        """,
        new() { Target = Target.Net472 });
}
