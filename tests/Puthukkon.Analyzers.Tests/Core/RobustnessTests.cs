using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Tests.Core;

/// <summary>No rule may throw, whatever the code looks like. The compiler reports a throwing analyzer as AD0001.</summary>
public class RobustnessTests
{
    // Unusual shapes: every kind of loop, function, creation, pattern and member, plus legacy calls in odd places.
    private const string KitchenSink = """
        using System;
        using System.Collections.Generic;
        using System.Data;
        using System.Diagnostics;
        using System.IO;
        using System.Linq;
        using System.Net.Http;
        using System.Security.Cryptography;
        using System.Text;
        using System.Threading;
        using System.Threading.Tasks;

        namespace Sink;

        public delegate int Calc(int a);
        public enum Kind : byte { A, B = 5 }
        public interface IShape<in T> { int Area { get; } int Of(T t) => 1; event EventHandler Changed; }
        public record struct Point(int X, int Y);
        public record Person(string Name) { public string Upper => Name.ToUpper(); }
        public abstract partial class Base<T> : IDisposable, IComparer<T> where T : class, new()
        {
            protected Base(string s = "") : this(s, 1) { }
            private Base(string s, int i) { if (s == null) throw new ArgumentNullException("s"); if (i < 0) throw new ArgumentOutOfRangeException(nameof(i)); }
            ~Base() { Dispose(false); }
            static Base() { }
            public abstract Task<T> Load(CancellationToken ct);
            public virtual void Dispose() => Dispose(true);
            protected virtual void Dispose(bool disposing) { }
            public int Compare(T x, T y) => 0;
            public static Base<T> operator +(Base<T> a, Base<T> b) => a;
            public static implicit operator string(Base<T> b) => null;
            public string this[int i, string s] { get => s; set { } }
            public event EventHandler E { add { } remove { } }
        }
        public unsafe struct Raw { public fixed byte Data[4]; public int* P; }
        public static class Ext { public static T Id<T>(this T t) => t; public static async void Fire(this Task t) => await t; }
        public class Sink : Base<object>
        {
            private static readonly Dictionary<string, int> Map = new() { ["a"] = 1 }, Second = new();
            private readonly object _lock = new();
            private readonly Lazy<HttpClient> _client = new(() => new HttpClient());
            private string _name, _other;
            public string Name { get => _name; set { if (_name == value) return; _name = value; } }
            public DateTime BirthDate { get; init; } = DateTime.Now;
            public override async Task<object> Load(CancellationToken ct)
            {
                await using var stream = new MemoryStream();
                await foreach (var i in Numbers().WithCancellation(ct).ConfigureAwait(false)) { if (i > 1) break; else continue; }
                var (a, b) = (1, "x"); (a, b) = (2, "y");
                for (; ; ) { a++; break; }
                for (int i = 0, j = 5; i < j; i++, j--) { b += i; Thread.Sleep(1); }
                foreach (var (k, v) in Map) b += k + v;
                foreach (var c in "abc") { goto done; }
                while (a-- > 0) { try { int.Parse(b); } catch (FormatException) when (a > 2) { } catch { throw; } finally { a--; } }
                do { b = string.Format("{0}{1}", a, b); } while (false);
                done:
                lock (_lock) { lock (this) { if (!Map.ContainsKey("a")) Map["a"] = 1; } }
                var r = a switch { 1 => "a", > 5 and < 9 => "b", _ when b is { Length: 3 } => "c", _ => null };
                switch (a) { case 1: case 2: return null; case int n when n > 4: break; default: goto case 1; }
                Func<int, Task<int>> f = async x => { await Task.Yield(); return x; };
                Calc g = delegate (int x) { return x; }; g += static x => x; g -= null;
                async Task Local<T>(T t) where T : struct { await f(1).ContinueWith(_ => { }); Task.Run(() => f(2)).Wait(); }
                await Local(1); _ = Local(2); Task.WaitAll(f(1), f(2)); Task.WaitAll();
                var q = from x in Map where x.Value > 1 orderby x.Key descending, x.Value group x by x.Key into y let z = y.First() select new { z.Key, y };
                var ports = q.OrderBy(x => x.Key).First(); q.GroupBy(x => x.Key).Select(x => x.First());
                var url = $"a?b={b}&c={{x}}" + $@"\{a:N2}" + a + 'c' + null; await _client.Value.GetAsync(url); _client.Value?.GetAsync(b)?.Wait();
                var m = new int[2, 3]; var jag = new[] { new[] { 1 }, Array.Empty<int>() }; m[0, 1] += jag[0]?[0] ?? 0;
                var e = new Random(); new Random(); e.Next().ToString().Id().Trim().Replace("a", "b");
                var w = Stopwatch.StartNew(); using (w as IDisposable) { } w.Stop(); Console.WriteLine(w.Elapsed + "" + w);
                using (var reader = new StreamReader("a")) { } using (new StreamReader("a")) { } using StreamReader r1 = new("a"), r2 = new("b");
                foreach (var file in Directory.GetFiles("a")) foreach (var other in Directory.GetFiles(file).Take(1)) File.Delete(other);
                checked { a = unchecked(a + 1); } unsafe { int* p = stackalloc int[3]; p[0] = *p; fixed (char* s = b) { } }
                Span<int> span = stackalloc[] { 1, 2 }; ref var first = ref span[0]; first = default; var idx = span[^1]; var slice = span[1..];
                if (b is string { Length: > 0 } text && text is not null or "x") _ = text!; var t = typeof(Dictionary<,>); var si = sizeof(int);
                object o = new { a, b }; dynamic d = o; d.Foo(d.Bar).Result.Wait(); var cd = d["x"] + d.Count; b = d?.ToString();
                b = b ?? throw new ArgumentNullException(); b ??= ""; _ = b?.Length.ToString(); (b) += "x"; b = b + "x"; return new Sink { Name = "a", ["a"] = null }; 
            }
            private object this[string s] { get => null; set { } }
            private async IAsyncEnumerable<int> Numbers() { yield return 1; await Task.Yield(); yield break; }
            private Tuple<int, string> Pair() => Tuple.Create(1, "a");
            [Obsolete("x")] public DataTable Table([System.Runtime.CompilerServices.CallerMemberName] string password = null, params object[] args) { SHA1.Create(); return null; }
            [ThreadStatic] static int _count; const string Url = "https://ports.example.com"; volatile bool _on; extern static int Native();
        }
        """;

    // What an editor holds while somebody is typing.
    private static readonly string[] Broken =
    [
        "class C { void M() { var x = ; x.; foreach (var in ) { } for (;;",
        "class C { void M() { new (; new HttpClient(.GetAsync(; string.Format(); string.Format(\"{0\", 1); \"a\" += ; } }",
        "class { public { get; set } ~() => ; this[ ] => ; } class C : , IDisposable, System.ICloneable { C( : base( { } }",
        "using System; class C { Missing M(Missing a) { if (a == null) throw new ; if (a) throw; a.Result.Wait().X(); return Tuple.Create(; } [Missing(typeof(] void N() { } }",
        "await System.Threading.Tasks.Task.Delay(1); return 5; void F() { lock () { } using (var x = ) { } try { } switch (1) { case : } }",
        "using System.IO; class C { string M(string p) { using (var r = new StreamReader(p)) r.ReadToEnd( } Random r = new(5, ); object o = new object[] { new Random( }; }",
        "",
    ];

    private static readonly ImmutableArray<DiagnosticAnalyzer> All =
    [
        .. typeof(PuthukkonAnalyzer).Assembly.GetTypes().Where(t => !t.IsAbstract && typeof(DiagnosticAnalyzer).IsAssignableFrom(t))
            .Select(t => (DiagnosticAnalyzer)Activator.CreateInstance(t)!),
    ];

    private static readonly string[] Libraries =
    [
        Stubs.SystemWeb, Stubs.WebApi, Stubs.AspNetCore, Stubs.Containers, Stubs.Caching, Stubs.Redis, Stubs.EF6, Stubs.EFCore, Stubs.LogLibraries, Stubs.Serilog,
        Stubs.MinimalApi, Stubs.MsTest, Stubs.Xunit,
    ];

    [Theory]
    [InlineData(Target.Net472, false)]
    [InlineData(Target.Net472Packages, false)]
    [InlineData(Target.Net80, false)]
    [InlineData(Target.Net100, false)]
    [InlineData(Target.Net100, true)]
    public async Task Rules_survive_unusual_code(Target target, bool withLibraries)
    {
        var reported = await AssertNoCrash(KitchenSink, target, withLibraries);
        Assert.InRange(reported.Select(d => d.Id).Distinct().Count(), 10, int.MaxValue); // The rules did look at the code.
    }

    public static TheoryData<int> BrokenIndexes => [.. Enumerable.Range(0, Broken.Length)];

    [Theory]
    [MemberData(nameof(BrokenIndexes))]
    public async Task Rules_survive_broken_code(int index)
    {
        await AssertNoCrash(Broken[index], Target.Net472Packages, false);
        await AssertNoCrash(Broken[index], Target.Net100, true);
    }

    // Cuts the sample at many places, as if the rest was not typed yet.
    [Fact]
    public async Task Rules_survive_unfinished_code()
    {
        var lines = KitchenSink.Split('\n');
        for (var count = 12; count < lines.Length; count += 6)
            await AssertNoCrash(string.Join("\n", lines.Take(count)) + "\n var x = ", Target.Net100, false);
    }

    private static async Task<ImmutableArray<Diagnostic>> AssertNoCrash(string source, Target target, bool withLibraries)
    {
        var compilation = await Analyze.CompileAsync(source, target);
        if (withLibraries)
            compilation = compilation.AddSyntaxTrees(Libraries.Select((l, i) => CSharpSyntaxTree.ParseText(l, new CSharpParseOptions(LanguageVersion.CSharp14), $"Library{i}.cs")));

        var options = new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true)
            .WithSpecificDiagnosticOptions(new Dictionary<string, ReportDiagnostic> { ["PTK109"] = ReportDiagnostic.Info, ["PTK191"] = ReportDiagnostic.Info });
        var crashes = new List<string>();
        var result = compilation.WithOptions(options).WithAnalyzers(
            All, new CompilationWithAnalyzersOptions(new AnalyzerOptions([]), (e, a, _) => { lock (crashes) crashes.Add($"{a.GetType().Name}: {e}"); }, true, false));
        var reported = await result.GetAnalyzerDiagnosticsAsync();
        Assert.Empty(crashes);
        return reported;
    }
}
