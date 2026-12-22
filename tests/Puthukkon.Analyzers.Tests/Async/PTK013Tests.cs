using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK013Tests : RuleTests<PTK013_StartNewAnalyzer, PTK013_StartNewCodeFix>
{
    protected override string Positive => """
        using System.Threading.Tasks;
        class C { Task<int> M() => {|PTK013:Task.Factory.StartNew(() => 1)|}; }
        """;

    [Fact]
    public Task Fixes_sync_and_async_delegates() => Fix(
        """
        using System.Threading.Tasks;
        class C
        {
            int Compute() => 1;
            async Task M()
            {
                // comment
                var a = {|PTK013:Task.Factory.StartNew(() => Compute())|}; // tail
                var b = {|PTK013:Task.Factory.StartNew<int>(Compute)|};
                await {|PTK013:Task.Factory.StartNew(() => { })|};
                await {|PTK013:Task.Factory.StartNew(async () => await Task.Yield())|};
                await {|PTK013:Task.Factory.StartNew(async () => await Task.Yield())|}.Unwrap();
                {|PTK013:Task.Factory.StartNew<Task>(async () => await Task.Yield())|};
            }
        }
        """,
        """
        using System.Threading.Tasks;
        class C
        {
            int Compute() => 1;
            async Task M()
            {
                // comment
                var a = Task.Run(() => Compute()); // tail
                var b = Task.Run<int>(Compute);
                await Task.Run(() => { });
                await Task.Run(async () => await Task.Yield());
                await Task.Run(async () => await Task.Yield());
                Task.Run(async () => await Task.Yield());
            }
        }
        """);

    [Fact]
    public Task Async_delegate_raises_severity_and_keeps_used_nested_task() => Check(
        """
        using System.Threading.Tasks;
        class C { Task<Task> M() => Task.Factory.StartNew(async () => await Task.Yield()); }
        """,
        new() { Expected = [new DiagnosticResult("PTK013", DiagnosticSeverity.Warning).WithSpan("/0/Test0.cs", 2, 29, 2, 82)] });

    [Fact]
    public Task Ignores_calls_with_options() => Check("""
        using System.Threading;
        using System.Threading.Tasks;
        class Factory { public int StartNew(System.Func<int> f) => 1; }
        class C
        {
            void M(CancellationToken ct, TaskFactory custom, Factory f)
            {
                Task.Factory.StartNew(() => { }, TaskCreationOptions.LongRunning);
                Task.Factory.StartNew(() => { }, ct);
                Task.Factory.StartNew(s => { }, "state");
                custom.StartNew(() => { });
                f.StartNew(() => 1);
            }
        }
        """);

    [Fact]
    public Task Method_groups_are_a_hint_in_old_language_versions() => Check(
        "using System.Threading.Tasks; class C { void W() { } Task M() => {|PTK013:Task.Factory.StartNew(W)|}; }",
        new() { Target = Target.Net472, Language = LanguageVersion.CSharp7 });
}
