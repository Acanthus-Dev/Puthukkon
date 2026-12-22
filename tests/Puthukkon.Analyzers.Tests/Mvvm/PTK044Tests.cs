using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK044Tests : HintTests<PTK044_ClickHandlerAnalyzer>
{
    protected override string Positive =>
        """
        using System.Windows;
        class PortViewModel { public void Save() { } }
        class V : FrameworkElement
        {
            private readonly PortViewModel _vm = new PortViewModel();
            private void {|PTK044:Save_Click|}(object s, RoutedEventArgs e) => _vm.Save();
            private void {|PTK044:Save2_Click|}(object s, RoutedEventArgs e) { _vm.Save(); }
            private void Own_Click(object s, RoutedEventArgs e) => M();
            private void Two_Click(object s, RoutedEventArgs e) { M(); _vm.Save(); }
            private void M() { }
        }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wpf);
}
