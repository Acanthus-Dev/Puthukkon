using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK016Tests : HintTests<PTK016_BeginEndAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.IO;
        class C { void M(Stream s, byte[] b, Action a) { {|PTK016:s.BeginRead(b, 0, 1, null, null)|}; a.BeginInvoke(null, null); } }
        """;
}
