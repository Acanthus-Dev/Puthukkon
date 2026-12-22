using System.Threading.Tasks;
using Puthukkon.Analyzers.Logging;

namespace Puthukkon.Analyzers.Tests.Logging;

public class PTK075Tests : HintTests<PTK075_LoggingInLoopAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using Microsoft.Extensions.Logging;
        class C
        {
            void M(ILogger l, int[] a)
            {
                foreach (var i in a)
                {
                    {|PTK075:l.LogDebug("Port {Id}", i)|};
                    l.LogDebug("Next");
                    try { } catch (Exception e) { l.LogError(e, "Port {Id}", i); }
                }
                l.LogDebug("Port {Id}", 5);
            }
        }
        """;
}
