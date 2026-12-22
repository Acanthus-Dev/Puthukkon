using System.Threading.Tasks;
using Puthukkon.Analyzers.Exceptions;
using Puthukkon.CodeFixes.Exceptions;

namespace Puthukkon.Analyzers.Tests.Exceptions;

public class PTK301Tests : RuleTests<PTK301_LogExceptionMessageAnalyzer, PTK301_LogExceptionMessageCodeFix>
{
    protected override string Positive =>
        """
        using System;
        using Microsoft.Extensions.Logging;
        class C { void M(ILogger l) { try { } catch (Exception ex) { {|PTK301:l.LogError(ex.Message)|}; } } }
        """;

    [Fact]
    public Task Passes_the_exception() => Fix(
        """
        using System;
        using Microsoft.Extensions.Logging;
        class C
        {
            void M(ILogger l, int id)
            {
                try { }
                catch (Exception ex)
                {
                    {|PTK301:l.LogError(ex.Message)|}; // oops
                    {|PTK301:l.LogWarning("Port {Id}: {Error}", id, ex.Message)|};
                    {|PTK301:l.LogError(new EventId(5), ex.ToString())|};
                    l.LogError(ex, ex.Message);
                    l.LogError("Port {Id}", id);
                }
            }
            void Outside(ILogger l, Exception ex) => l.LogError(ex.Message);
        }
        """,
        """
        using System;
        using Microsoft.Extensions.Logging;
        class C
        {
            void M(ILogger l, int id)
            {
                try { }
                catch (Exception ex)
                {
                    l.LogError(ex, "{Message}", ex.Message); // oops
                    l.LogWarning(ex, "Port {Id}: {Error}", id, ex.Message);
                    l.LogError(new EventId(5), ex, "{Message}", ex.Message);
                    l.LogError(ex, ex.Message);
                    l.LogError("Port {Id}", id);
                }
            }
            void Outside(ILogger l, Exception ex) => l.LogError(ex.Message);
        }
        """);
}
