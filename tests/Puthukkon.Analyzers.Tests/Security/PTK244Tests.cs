using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Security;

public class PTK244Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using Azure.Identity;
        class C { object a = {|PTK244:new ClientSecretCredential("a", "b", "c")|}; object b = new DefaultAzureCredential(); }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Azure);
}
