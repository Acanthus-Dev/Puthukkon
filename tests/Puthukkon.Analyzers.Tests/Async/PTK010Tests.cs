using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK010Tests : RuleTests<PTK010_SyncOverAsyncAnalyzer, PTK010_SyncOverAsyncCodeFix>
{
    protected override string Positive => """
        using System.Threading.Tasks;
        class C
        {
            Task<int> GetAsync() => Task.FromResult(1);
            public int Load() => {|PTK010:GetAsync().Result|};
        }
        """;

    [Fact]
    public Task Awaits_in_async_functions() => Fix(
        """
        using System;
        using System.Threading.Tasks;
        class C
        {
            Task<string> GetAsync() => Task.FromResult("");
            ValueTask<string> GetValueAsync() => new("");
            public async Task M(Task t)
            {
                await Task.Yield();
                // comment
                var a = {|PTK010:GetAsync().Result|}; // tail
                var b = {|PTK010:GetAsync().Result|}.Length;
                {|PTK010:t.Wait()|};
                var c = {|PTK010:GetAsync().GetAwaiter().GetResult()|};
                var d = {|PTK010:GetValueAsync().ConfigureAwait(false).GetAwaiter().GetResult()|};
                Func<Task<string>> f = async () => { await Task.Yield(); return {|PTK010:GetAsync().Result|}; };
            }
        }
        """,
        """
        using System;
        using System.Threading.Tasks;
        class C
        {
            Task<string> GetAsync() => Task.FromResult("");
            ValueTask<string> GetValueAsync() => new("");
            public async Task M(Task t)
            {
                await Task.Yield();
                // comment
                var a = await GetAsync(); // tail
                var b = (await GetAsync()).Length;
                await t;
                var c = await GetAsync();
                var d = await GetValueAsync().ConfigureAwait(false);
                Func<Task<string>> f = async () => { await Task.Yield(); return await GetAsync(); };
            }
        }
        """);

    [Fact]
    public Task Makes_private_methods_async_with_their_callers() => Fix(
        """
        class C
        {
            System.Threading.Tasks.Task<int> GetAsync(int id) => System.Threading.Tasks.Task.FromResult(id);

            private int Load(int id)
            {
                return {|PTK010:GetAsync(id).Result|} + {|PTK010:GetAsync(id + 1).Result|};
            }

            static void Save() => {|PTK010:System.Threading.Tasks.Task.Delay(1).Wait()|};

            public async System.Threading.Tasks.Task ShowAsync(int id)
            {
                var sum = Load(id) + this.Load(Load(2));
                Save();
                await GetAsync(sum);
            }
        }
        """,
        """
        using System.Threading.Tasks;

        class C
        {
            System.Threading.Tasks.Task<int> GetAsync(int id) => System.Threading.Tasks.Task.FromResult(id);

            private async Task<int> Load(int id)
            {
                return await GetAsync(id) + await GetAsync(id + 1);
            }

            static async Task Save() => await System.Threading.Tasks.Task.Delay(1);

            public async System.Threading.Tasks.Task ShowAsync(int id)
            {
                var sum = await Load(id) + await this.Load(await Load(2));
                await Save();
                await GetAsync(sum);
            }
        }
        """);

    [Fact]
    public Task Only_a_hint_when_the_method_cannot_become_async() => Check("""
        using System;
        using System.Threading.Tasks;
        class C : IDisposable
        {
            readonly object _sync = new();
            Task<int> GetAsync() => Task.FromResult(1);
            public int Public() => {|PTK010:GetAsync().Result|};
            public void Dispose() => {|PTK010:GetAsync().Wait()|};
            int Property => {|PTK010:GetAsync().Result|};
            private int SyncCaller() => {|PTK010:GetAsync().Result|};
            public int Use() => SyncCaller();
            private int AsDelegate() => {|PTK010:GetAsync().Result|};
            public Func<int> Use2() => AsDelegate;
            private void Out(out int x) { x = {|PTK010:GetAsync().Result|}; }
            public async Task M()
            {
                await Task.Yield();
                Out(out _);
                lock (_sync) { Console.WriteLine({|PTK010:GetAsync().Result|}); }
                try { {|PTK010:GetAsync().Wait()|}; } catch (AggregateException) { }
            }
        }
        """);

    [Fact]
    public Task Ignores_completed_tasks_and_look_alikes() => Check("""
        using System.Collections.Generic;
        using System.Linq;
        using System.Threading.Tasks;
        class Box { public int Result { get; set; } public void Wait() { } }
        class C
        {
            Task<int> GetAsync() => Task.FromResult(1);
            public async Task M(Box box, List<Task<int>> many)
            {
                var a = GetAsync();
                var b = GetAsync();
                await Task.WhenAll(a, b);
                var sum = a.Result + b.Result;
                await Task.WhenAll(many);
                var all = many.Select(t => t.Result).ToList();
                foreach (var t in many) sum += t.Result;
                var first = await Task.WhenAny(many);
                sum += first.Result;
                var c = GetAsync();
                if (c.IsCompletedSuccessfully) sum += c.Result;
                _ = GetAsync().ContinueWith(t => t.Result + 1);
                box.Wait();
                sum += box.Result + Task.FromResult(2).Result;
                var name = nameof(Task<int>.Result);
            }
        }
        """);

    [Fact]
    public Task Conservative_mode_only_hints() => Check(
        """
        using System.Threading.Tasks;
        class C { async Task M(Task t) { await Task.Yield(); {|PTK010:t.Wait()|}; } }
        """,
        Conservative);

    [Fact]
    public Task Main_is_ignored_before_csharp_7_1() => Check(
        "using System.Threading.Tasks; class P { static void Main() { Task.Delay(1).Wait(); } }",
        new() { Target = Target.Net472, Language = LanguageVersion.CSharp7, Output = OutputKind.ConsoleApplication });

    [Fact]
    public Task Works_on_net472() => Fix(
        "using System.Threading.Tasks; class C { async Task<int> M(Task<int> t) { await Task.Yield(); return {|PTK010:t.Result|}; } }",
        "using System.Threading.Tasks; class C { async Task<int> M(Task<int> t) { await Task.Yield(); return await t; } }",
        Target.Net472);

    [Fact]
    public Task Test_methods_get_suggestion_severity() => Check(
        """
        using System.Threading.Tasks;
        class FactAttribute : System.Attribute { }
        class C { [Fact] public void T() { Task.Delay(1).Wait(); } }
        """,
        new() { Expected = [new DiagnosticResult("PTK010", DiagnosticSeverity.Info).WithSpan("/0/Test0.cs", 3, 36, 3, 56)] });
}
