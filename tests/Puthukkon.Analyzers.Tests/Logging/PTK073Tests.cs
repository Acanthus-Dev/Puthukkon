using System.Threading.Tasks;
using Puthukkon.Analyzers.Logging;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK073Tests : HintTests<PTK073_NLogAnalyzer>
{
    protected override string Positive =>
        """
        using NLog;
        class C { static readonly Logger Log = {|PTK073:LogManager.GetCurrentClassLogger()|}; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.LogLibraries);
}
