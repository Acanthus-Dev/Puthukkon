using System.Threading.Tasks;
using Puthukkon.Analyzers.Logging;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK072Tests : HintTests<PTK072_Log4NetAnalyzer>
{
    protected override string Positive =>
        """
        using log4net;
        class C { static readonly ILog Log = {|PTK072:LogManager.GetLogger(typeof(C))|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.LogLibraries);
}
