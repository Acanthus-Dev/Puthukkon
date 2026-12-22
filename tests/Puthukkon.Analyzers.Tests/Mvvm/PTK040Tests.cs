using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;
using Puthukkon.CodeFixes.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK040Tests : RuleTests<PTK040_ObservablePropertyAnalyzer, PTK040_ObservablePropertyCodeFix>
{
    private static readonly TestOptions Generated = new() { Generators = true };

    protected override string Positive => """
        using CommunityToolkit.Mvvm.ComponentModel;
        class Vm : ObservableObject
        {
            private string _name = "";
            public string {|PTK040:Name|} { get => _name; set => SetProperty(ref _name, value); }
        }
        """;

    [Fact]
    public Task Fixes_every_setter_shape() => Fix(
        """
        using System.Collections.Generic;
        using CommunityToolkit.Mvvm.ComponentModel;
        using CommunityToolkit.Mvvm.Input;

        public class Outer
        {
            public class Vm : ObservableObject
            {
                private string? _name; // the name
                private int m_count = 3;
                private int _width;
                private int _height;
                private bool isBusy;

                public IRelayCommand Save { get; } = new RelayCommand(() => { });

                public int Area => _width * _height;

                /// <summary>The name.</summary>
                public string? {|PTK040:Name|}
                {
                    get => _name;
                    set
                    {
                        if (_name != value)
                        {
                            _name = value;
                            OnPropertyChanged();
                        }
                    }
                }

                public int {|PTK040:Count|}
                {
                    get { return m_count; }
                    set { SetProperty(ref m_count, value); }
                }

                public int {|PTK040:Width|}
                {
                    get { return this._width; }
                    set
                    {
                        if (value == this._width) return;
                        this._width = value;
                        OnPropertyChanged(nameof(Width));
                        OnPropertyChanged(nameof(Area));
                    }
                }

                public int {|PTK040:Height|}
                {
                    get => _height;
                    set { if (SetProperty(ref _height, value)) OnPropertyChanged("Area"); }
                }

                public bool {|PTK040:IsBusy|}
                {
                    get => isBusy;
                    set
                    {
                        if (!EqualityComparer<bool>.Default.Equals(isBusy, value))
                        {
                            isBusy = value;
                            OnPropertyChanged();
                            Save.NotifyCanExecuteChanged();
                        }
                    }
                }

                public string Text() => Name + Count + Width + Height + IsBusy;
            }
        }
        """,
        """
        using System.Collections.Generic;
        using CommunityToolkit.Mvvm.ComponentModel;
        using CommunityToolkit.Mvvm.Input;

        public partial class Outer
        {
            public partial class Vm : ObservableObject
            {
                /// <summary>The name.</summary>
                [ObservableProperty]
                private string? _name; // the name
                [ObservableProperty]
                private int m_count = 3;
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Area))]
                private int _width;
                [ObservableProperty]
                [NotifyPropertyChangedFor(nameof(Area))]
                private int _height;
                [ObservableProperty]
                [NotifyCanExecuteChangedFor(nameof(Save))]
                private bool isBusy;

                public IRelayCommand Save { get; } = new RelayCommand(() => { });

                public int Area => _width * _height;

                public string Text() => Name + Count + Width + Height + IsBusy;
            }
        }
        """,
        Generated);

    [Fact]
    public Task Replaces_a_hand_written_implementation() => Fix(
        """
        using System;
        using System.ComponentModel;
        using System.Runtime.CompilerServices;

        public class Vm : INotifyPropertyChanged, IDisposable
        {
            private string? _name;
            private int _age;

            public event PropertyChangedEventHandler? PropertyChanged;

            public string? {|PTK040:Name|}
            {
                get => _name;
                set { if (_name != value) { _name = value; OnPropertyChanged(); } }
            }

            public int {|PTK040:Age|} { get => _age; set { if (_age != value) { _age = value; OnPropertyChanged("Age"); } } }

            public void Dispose() { OnPropertyChanged(nameof(Name)); }

            protected void OnPropertyChanged([CallerMemberName] string? name = null)
            {
                PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
            }
        }
        """,
        """
        using System;
        using CommunityToolkit.Mvvm.ComponentModel;

        public partial class Vm : ObservableObject, IDisposable
        {
            [ObservableProperty]
            private string? _name;
            [ObservableProperty]
            private int _age;

            public void Dispose() { OnPropertyChanged(nameof(Name)); }
        }
        """,
        Generated);

    [Fact]
    public Task Uses_the_attribute_when_there_is_another_base_class() => Fix(
        """
        using System.ComponentModel;
        using CommunityToolkit.Mvvm.ComponentModel;

        public class Base { }

        public class Vm : Base, INotifyPropertyChanged
        {
            private int _age;
            public event PropertyChangedEventHandler? PropertyChanged;
            public int {|PTK040:Age|} { get => _age; set { if (_age != value) { _age = value; OnPropertyChanged("Age"); } } }
            private void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        """,
        """
        using System.ComponentModel;
        using CommunityToolkit.Mvvm.ComponentModel;

        public class Base { }

        [INotifyPropertyChanged]
        public partial class Vm : Base
        {
            [ObservableProperty]
            private int _age;
        }
        """,
        Generated);

    [Fact]
    public Task Forwards_property_attributes() => Fix(
        """
        using System.Text.Json.Serialization;
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            private int _age;
            [JsonIgnore]
            public int {|PTK040:Age|} { get => _age; set => SetProperty(ref _age, value); }
        }
        """,
        """
        using System.Text.Json.Serialization;
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            [ObservableProperty]
            [property: JsonIgnore]
            private int _age;
        }
        """,
        Generated);

    private const string Styles = """
        using CommunityToolkit.Mvvm.ComponentModel;

        class Vm : ObservableObject
        {
            private int _age;
            private int _used;

            // how old
            public int {|PTK040:Age|} { get => _age; set => SetProperty(ref _age, value); }

            public int {|PTK040:Used|} { get => _used; set => SetProperty(ref _used, value); }

            int M() => _used;
        }
        """;

    [Fact]
    public Task Partial_property_style() => Fix(
        Styles,
        """
        using CommunityToolkit.Mvvm.ComponentModel;

        partial class Vm : ObservableObject
        {
            [ObservableProperty]
            private int _used;

            // how old
            [ObservableProperty]
            public partial int Age { get; set; }

            int M() => _used;
        }
        """,
        Generated with { Config = ["puthukkon.mvvm.style = partial_property"] });

    [Fact]
    public Task Falls_back_to_fields_when_partial_properties_are_unsupported() => Fix(
        Styles,
        """
        using CommunityToolkit.Mvvm.ComponentModel;

        partial class Vm : ObservableObject
        {
            // how old
            [ObservableProperty]
            private int _age;
            [ObservableProperty]
            private int _used;

            int M() => _used;
        }
        """,
        new() { Target = Target.Net80, Config = ["puthukkon.mvvm.style = partial_property"], Generators = true });

    [Fact]
    public Task Hints_when_the_property_cannot_be_generated() => Check("""
        using System.ComponentModel;
        using CommunityToolkit.Mvvm.ComponentModel;
        public class MyBase : INotifyPropertyChanged
        {
            public event PropertyChangedEventHandler? PropertyChanged;
            protected virtual void OnPropertyChanged(string name) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
        }
        public class A : MyBase { private int _x; public int {|PTK040:X|} { get => _x; set { if (_x != value) { _x = value; OnPropertyChanged("X"); } } } }
        public class B : ObservableObject
        {
            private int _x, y; private int _a; private int _b; private int _c;
            public int {|PTK040:Renamed|} { get => _a; set => SetProperty(ref _a, value); }
            public virtual int {|PTK040:B1|} { get => _b; set => SetProperty(ref _b, value); }
            public int {|PTK040:C|} { get => _c; private set => SetProperty(ref _c, value); }
            private int _always;
            public int {|PTK040:Always|} { get => _always; set { _always = value; OnPropertyChanged(); } }
        }
        """);

    [Fact]
    public Task Aggressive_mode_accepts_the_missing_comparison() => Fix(
        """
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            private int _x;
            public int {|PTK040:X|} { get => _x; set { _x = value; OnPropertyChanged(); } }
        }
        """,
        """
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            [ObservableProperty]
            private int _x;
        }
        """,
        Aggressive with { Generators = true });

    [Fact]
    public Task Ignores_other_properties() => Check("""
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            private int _x, _pair;
            private int _y;
            private int _z;
            private static int _s;
            public int Auto { get; set; }
            public int Plain { get => _y; set => _y = value; }
            public int Logic { get => _y; set { if (SetProperty(ref _y, value)) Save(); } }
            public int Other { get => _z; set { if (_y != value) { _z = value; OnPropertyChanged(); } } }
            public int Wrong { get => _z; set { if (_z != value) { _z = value; OnPropertyChanged(nameof(Auto)); } } }
            public int Static { get => _s; set => SetProperty(ref _s, value); }
            public int Shared { get => _x; set => SetProperty(ref _x, value); }
            void Save() { }
        }
        """);

    [Fact]
    public Task Silent_without_the_toolkit() => Check("""
        using System.ComponentModel;
        public class Vm : INotifyPropertyChanged
        {
            private int _x;
            public event PropertyChangedEventHandler PropertyChanged;
            public int X { get { return _x; } set { if (_x != value) { _x = value; OnPropertyChanged("X"); } } }
            void OnPropertyChanged(string n) { PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n)); }
        }
        """, Target.Net472);

    [Fact]
    public Task Net472_with_the_toolkit() => Fix(
        """
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            private int _x;
            public int {|PTK040:X|} { get => _x; set => SetProperty(ref _x, value); }
        }
        """,
        """
        using CommunityToolkit.Mvvm.ComponentModel;
        partial class Vm : ObservableObject
        {
            [ObservableProperty]
            private int _x;
        }
        """,
        new() { Target = Target.Net472Packages, Language = Microsoft.CodeAnalysis.CSharp.LanguageVersion.CSharp8, Generators = true });
}
