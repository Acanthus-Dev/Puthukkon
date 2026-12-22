using System.Threading.Tasks;
using Puthukkon.Analyzers.Security;

namespace Puthukkon.Analyzers.Tests.Security;

public class PTK241Tests : HintTests<PTK241_WeakKeyDerivationAnalyzer>
{
    protected override string Positive =>
        """
        using System.Security.Cryptography;
        class C
        {
            object a = {|PTK241:new Rfc2898DeriveBytes("a", new byte[8])|};
            object b = {|PTK241:new Rfc2898DeriveBytes("a", new byte[8], 5)|};
            object c = new Rfc2898DeriveBytes("a", new byte[8], 5, HashAlgorithmName.SHA256);
        }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
