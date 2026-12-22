using System.Threading.Tasks;
using Puthukkon.Analyzers.Async;
using Puthukkon.CodeFixes.Async;

namespace Puthukkon.Analyzers.Tests.Async;

public class PTK011Tests : RuleTests<PTK011_AsyncVoidAnalyzer, PTK011_AsyncVoidCodeFix>
{
    protected override string Positive => """
        using System.Threading.Tasks;
        class C { private async void {|PTK011:Refresh|}() { await Task.Yield(); } }
        """;

    [Fact]
    public Task Fixes_methods_and_local_functions() => Fix(
        """
        class C
        {
            // refreshes
            private async void {|PTK011:Refresh|}() { await System.Threading.Tasks.Task.Yield(); }

            public static async void {|PTK011:Run|}(C c)
            {
                await System.Threading.Tasks.Task.Yield();
                c.Refresh();
                Local();
                async void {|PTK011:Local|}() => await System.Threading.Tasks.Task.Yield();
            }
        }
        """,
        """
        using System.Threading.Tasks;

        class C
        {
            // refreshes
            private async Task Refresh() { await System.Threading.Tasks.Task.Yield(); }

            public static async Task Run(C c)
            {
                await System.Threading.Tasks.Task.Yield();
                c.Refresh();
                Local();
                async Task Local() => await System.Threading.Tasks.Task.Yield();
            }
        }
        """);

    [Fact]
    public Task Ignores_event_handlers_and_fixed_signatures() => Check("""
        using System;
        using System.Threading.Tasks;
        interface IJob { void Run(); }
        class MyArgs : EventArgs { }
        struct TappedEventArgs { }
        abstract class B { protected abstract void Do(); public virtual async void V() { await Task.Yield(); } }
        class C : B, IJob
        {
            async void OnClick(object sender, EventArgs e) { await Task.Yield(); }
            async void OnMine(object sender, MyArgs e) { await Task.Yield(); }
            async void OnTapped(object sender, TappedEventArgs e) { await Task.Yield(); }
            protected override async void Do() { await Task.Yield(); }
            public async void Run() { await Task.Yield(); }
            async Task Fine() { await Task.Yield(); }
            void Sync() { }
        }
        """);

    [Fact]
    public Task Delegates_keep_void() => Check(
        """
        using System.Threading.Tasks;
        class C { public async void {|PTK011:Tick|}() { await Task.Yield(); } }
        """,
        new() { Extra = ["class D { System.Action M(C c) => c.Tick; }"] });

    [Fact]
    public Task Works_on_net472() => Fix(
        "using System.Threading.Tasks; class C { async void {|PTK011:M|}() { await Task.Yield(); } }",
        "using System.Threading.Tasks; class C { async Task M() { await Task.Yield(); } }",
        Target.Net472);
}
