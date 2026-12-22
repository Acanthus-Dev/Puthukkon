using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK017Tests : RuleTests<PTK017_SyncIOAnalyzer, PTK017_SyncIOCodeFix>
{
    protected override string Positive =>
        """
        using System.IO;
        using System.Threading.Tasks;
        class C { async Task M() { var s = {|PTK017:File.ReadAllText("a")|}; await Task.Yield(); } }
        """;

    [Fact]
    public Task Awaits_and_passes_the_token() => Fix(
        """
        using System.IO;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task<int> M(Stream s, StreamReader r, CancellationToken stop)
            {
                var n = {|PTK017:File.ReadAllText("a")|}.Length;
                {|PTK017:s.Flush()|};
                {|PTK017:s.Read(new byte[1], 0, 1)|};
                return {|PTK017:r.ReadToEnd()|}.Length + n;
            }
        }
        """,
        """
        using System.IO;
        using System.Threading;
        using System.Threading.Tasks;
        class C
        {
            async Task<int> M(Stream s, StreamReader r, CancellationToken stop)
            {
                var n = (await File.ReadAllTextAsync("a", stop)).Length;
                await s.FlushAsync(stop);
                await s.ReadAsync(new byte[1], 0, 1, stop);
                return (await r.ReadToEndAsync(stop)).Length + n;
            }
        }
        """);

    [Fact]
    public Task In_memory_sync_and_lock() => Check(
        """
        using System.IO;
        using System.Threading.Tasks;
        class C
        {
            string Sync() => File.ReadAllText("a");
            async Task M(MemoryStream m, StringReader r, FileStream f, TextWriter w)
            {
                await Task.Yield();
                m.Flush(); r.ReadToEnd(); w.Write("a"); f.Dispose(); File.Exists("a");
                lock (this) { {|PTK017:f.Flush()|}; }
            }
        }
        """);

    [Fact]
    public Task No_async_file_methods_on_net472() => Fix(
        """
        using System.IO;
        using System.Threading.Tasks;
        class C { async Task M(StreamReader r) { File.ReadAllText("a"); {|PTK017:r.ReadToEnd()|}; await Task.Yield(); } }
        """,
        """
        using System.IO;
        using System.Threading.Tasks;
        class C { async Task M(StreamReader r) { File.ReadAllText("a"); await r.ReadToEndAsync(); await Task.Yield(); } }
        """,
        new() { Target = Target.Net472 });
}
