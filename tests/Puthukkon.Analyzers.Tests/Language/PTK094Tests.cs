using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK094Tests : HintTests<PTK094_DisposePatternAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        class A : IDisposable { public void Dispose() => Dispose(true); protected virtual void Dispose(bool d) { } ~{|PTK094:A|}() => Dispose(false); }
        sealed class B : IDisposable { public void Dispose() => Dispose(true); void {|PTK094:Dispose|}(bool d) { } }
        class Native : IDisposable { IntPtr _h; public void Dispose() => Dispose(true); protected virtual void Dispose(bool d) { } ~Native() => Dispose(false); }
        class Open : IDisposable { public void Dispose() => Dispose(true); protected virtual void Dispose(bool d) { } }
        sealed class Plain : IDisposable { public void Dispose() { } }
        """;
}
