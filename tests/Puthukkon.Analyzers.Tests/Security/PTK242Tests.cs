using System.Threading.Tasks;
using Puthukkon.Analyzers.Security;
using Puthukkon.CodeFixes.Security;

namespace Puthukkon.Analyzers.Tests.Security;

public class PTK242Tests : RuleTests<PTK242_CryptoRandomAnalyzer, PTK242_CryptoRandomCodeFix>
{
    protected override string Positive =>
        """
        using System.Security.Cryptography;
        class C { void M(byte[] b) { using (var r = {|PTK242:new RNGCryptoServiceProvider()|}) r.GetBytes(b); } }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Uses_the_base_class() => Fix(
        """
        using System.Security.Cryptography;
        class C
        {
            private readonly RNGCryptoServiceProvider _old = {|PTK242:new RNGCryptoServiceProvider()|};
            private readonly RandomNumberGenerator _new = {|PTK242:new RNGCryptoServiceProvider()|};
            void M(byte[] b)
            {
                RNGCryptoServiceProvider r = {|PTK242:new RNGCryptoServiceProvider()|}; // random
                {|PTK242:new RNGCryptoServiceProvider()|}.GetBytes(b);
            }
        }
        """,
        """
        using System.Security.Cryptography;
        class C
        {
            private readonly RNGCryptoServiceProvider _old = {|PTK242:new RNGCryptoServiceProvider()|};
            private readonly RandomNumberGenerator _new = RandomNumberGenerator.Create();
            void M(byte[] b)
            {
                RandomNumberGenerator r = RandomNumberGenerator.Create(); // random
                RandomNumberGenerator.Create().GetBytes(b);
            }
        }
        """,
        new() { Target = Target.Net472 });
}
