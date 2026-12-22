using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK045Tests : HintTests<PTK045_VisibilityConverterAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.Globalization;
        using System.Windows;
        using System.Windows.Data;
        class {|PTK045:A|} : IValueConverter { public object Convert(object value, Type t, object p, CultureInfo c) => (bool)value ? Visibility.Visible : Visibility.Collapsed; }
        class {|PTK045:B|} : IValueConverter { public object Convert(object value, Type t, object p, CultureInfo c) { return value is bool b && b ? Visibility.Visible : Visibility.Collapsed; } }
        class Inverted : IValueConverter { public object Convert(object value, Type t, object p, CultureInfo c) => (bool)value ? Visibility.Collapsed : Visibility.Visible; }
        class Null : IValueConverter { public object Convert(object value, Type t, object p, CultureInfo c) => value != null ? Visibility.Visible : Visibility.Collapsed; }
        """;

    protected override TestOptions Options => Stubs.With(Stubs.Wpf);
}
