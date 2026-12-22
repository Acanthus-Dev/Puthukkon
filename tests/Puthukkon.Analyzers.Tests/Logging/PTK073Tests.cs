using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK073Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using NLog;
        class C { static readonly Logger Log = {|PTK073:LogManager.GetCurrentClassLogger()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.LogLibraries);
}
