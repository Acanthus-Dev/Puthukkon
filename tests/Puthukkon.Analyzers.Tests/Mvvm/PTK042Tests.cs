using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Testing;
using Puthukkon.Analyzers.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK042Tests : HintTests<PTK042_CustomViewModelBaseAnalyzer>
{
    protected override string Positive => """
        using System.ComponentModel;
        public abstract class {|PTK042:ViewModelBase|} : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler? PropertyChanged;
            protected void OnPropertyChanged(string? name = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        """;

    [Fact]
    public Task Ignores_other_classes() => Check("""
        using System.ComponentModel;
        using CommunityToolkit.Mvvm.ComponentModel;
        public class Toolkit : ObservableObject { protected void OnPropertyChanged(int x) { } }
        public sealed class Sealed : INotifyPropertyChanged { public event PropertyChangedEventHandler? PropertyChanged; void OnPropertyChanged() => PropertyChanged?.Invoke(this, new("")); }
        public class Private : INotifyPropertyChanged { public event PropertyChangedEventHandler? PropertyChanged; private void OnPropertyChanged() => PropertyChanged?.Invoke(this, new("")); }
        public class None { protected void OnPropertyChanged() { } }
        """);

    [Fact]
    public Task Names_the_package_when_it_is_missing() => Check(
        """
        using System.ComponentModel;
        public class Vm : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler PropertyChanged;
            protected void SetProperty(string n) { PropertyChanged?.Invoke(this, null); }
        }
        """,
        new()
        {
            Target = Target.Net472,
            Expected =
            [
                new DiagnosticResult("PTK042", DiagnosticSeverity.Info).WithSpan("/0/Test0.cs", 2, 14, 2, 16)
                    .WithArguments("Vm", " (add package CommunityToolkit.Mvvm to enable this)"),
            ],
        });
}
