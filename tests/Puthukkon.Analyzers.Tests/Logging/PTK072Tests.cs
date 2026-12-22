using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK072Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using log4net;
        class C { static readonly ILog Log = {|PTK072:LogManager.GetLogger(typeof(C))|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.LogLibraries);
}
