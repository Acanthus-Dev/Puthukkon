using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK216Tests : HintTests<PTK216_CodeAccessSecurityAnalyzer>
{
    protected override string Positive =>
        """
        using System.Security;
        using System.Security.Permissions;
        class C
        {
            [{|PTK216:SecurityPermission(SecurityAction.Demand)|}] void M() { }
            object a = {|PTK216:new PermissionSet(PermissionState.None)|};
        }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };
}
