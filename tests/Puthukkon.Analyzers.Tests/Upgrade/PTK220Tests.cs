using System.Threading.Tasks;
using Puthukkon.Analyzers.Upgrade;

namespace Puthukkon.Analyzers.Tests.Upgrade;

public class PTK220Tests : HintTests<PTK220_EnterpriseLibraryAnalyzer>
{
    protected override string Positive =>
        """
        {|PTK220:using Microsoft.Practices.EnterpriseLibrary.Logging;|}
        class C { LogWriter w; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.EnterpriseLibrary);
}
