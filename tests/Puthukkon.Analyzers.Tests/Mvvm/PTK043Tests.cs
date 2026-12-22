using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;
using Puthukkon.CodeFixes.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK043Tests : RuleTests<PTK043_DispatcherInvokeAnalyzer, PTK043_DispatcherInvokeCodeFix>
{
    protected override string Positive =>
        """
        using System;
        using System.Threading.Tasks;
        class V : System.Windows.FrameworkElement { async Task M() { await Task.Yield(); {|PTK043:Dispatcher.Invoke(new Action(() => { }))|}; } }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wpf);

    [Fact]
    public Task Awaits_InvokeAsync() => Fix(
        """
        using System;
        using System.Threading.Tasks;
        class V : System.Windows.FrameworkElement
        {
            int _n;
            void N() { }
            async Task<int> M(Action given)
            {
                {|PTK043:Dispatcher.Invoke(new Action(() => _n = 5))|}; // set
                {|PTK043:Dispatcher.Invoke((Action)N)|};
                {|PTK043:Dispatcher.Invoke(given)|};
                {|PTK043:Dispatcher.Invoke(new Action(async () => await Task.Yield()))|};
                return {|PTK043:Dispatcher.Invoke(() => _n)|} + 1;
            }
            void Sync() => Dispatcher.Invoke(N);
        }
        """,
        """
        using System;
        using System.Threading.Tasks;
        class V : System.Windows.FrameworkElement
        {
            int _n;
            void N() { }
            async Task<int> M(Action given)
            {
                await Dispatcher.InvokeAsync(() => _n = 5); // set
                await Dispatcher.InvokeAsync(N);
                {|PTK043:Dispatcher.Invoke(given)|};
                {|PTK043:Dispatcher.Invoke(new Action(async () => await Task.Yield()))|};
                return await Dispatcher.InvokeAsync(() => _n) + 1;
            }
            void Sync() => Dispatcher.Invoke(N);
        }
        """,
        Stubs.With(Stubs.Wpf));
}
