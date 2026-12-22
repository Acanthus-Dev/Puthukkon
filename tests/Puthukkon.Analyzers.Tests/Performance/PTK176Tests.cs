using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK176Tests : HintTests<PTK176_ManualChunksAnalyzer>
{
    protected override string Positive =>
        """
        using System.Collections.Generic;
        using System.Linq;
        class C
        {
            void M(List<int> l, int size)
            {
                for (var i = 0; i < l.Count; i += size) { var c = {|PTK176:l.Skip(i).Take(size)|}.ToList(); }
                for (var i = 0; i < l.Count; i++) { var c = l.Skip(i).Take(size).ToList(); }
                var p = l.Skip(5).Take(size);
            }
        }
        """;
}
