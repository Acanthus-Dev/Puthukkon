using System.Threading.Tasks;
using Puthukkon.Analyzers.Security;

namespace Puthukkon.Analyzers.Tests.Security;

public class PTK240Tests : HintTests<PTK240_PasswordHashAnalyzer>
{
    protected override string Positive =>
        """
        using System.Security.Cryptography;
        class C
        {
            byte[] HashPassword(byte[] b) => {|PTK240:SHA256.HashData(b)|};
            object M(string password) => {|PTK240:MD5.Create()|};
            byte[] FileHash(byte[] b) => SHA256.HashData(b);
        }
        """;
}
