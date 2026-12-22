using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;
using Puthukkon.CodeFixes.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK041Tests : RuleTests<PTK041_RelayCommandAnalyzer, PTK041_RelayCommandCodeFix>
{
    private static readonly TestOptions Generated = new() { Generators = true };

    protected override string Positive => """
        using System.Windows.Input;
        using CommunityToolkit.Mvvm.Input;
        class Vm
        {
            private ICommand? _saveCommand;
            public ICommand {|PTK041:SaveCommand|} => _saveCommand ??= new RelayCommand(Save);
            private void Save() { }
        }
        """;

    [Fact]
    public Task Fixes_every_shape() => Fix(
        """
        using System.Threading;
        using System.Threading.Tasks;
        using System.Windows.Input;
        using CommunityToolkit.Mvvm.Input;

        public class Vm
        {
            private ICommand? _saveCommand;
            private IRelayCommand? _loadCommand;
            private RelayCommand<string>? _openCommand;

            public Vm()
            {
                CloseCommand = new RelayCommand(OnClose, () => CanClose);
                Dirty = true;
            }

            public ICommand {|PTK041:SaveCommand|} => _saveCommand ??= new RelayCommand(Save, CanSave);

            public IRelayCommand {|PTK041:LoadCommand|} { get { return _loadCommand ?? (_loadCommand = new AsyncRelayCommand(LoadAsync)); } }

            public ICommand {|PTK041:OpenCommand|} { get => _openCommand ??= new RelayCommand<string>(this.Open); }

            public ICommand {|PTK041:CloseCommand|} { get; }

            public bool Dirty { get; set; }

            public bool CanClose => !Dirty;

            /// <summary>Saves.</summary>
            private void Save() { }

            private bool CanSave() => Dirty;

            private async Task LoadAsync(CancellationToken ct) => await Task.Delay(1, ct);

            void Open(string? path) { }

            private void OnClose() { }

            public void Use() { SaveCommand.Execute(null); LoadCommand.Execute(null); OpenCommand.Execute("x"); CloseCommand.Execute(null); }
        }
        """,
        """
        using System.Threading;
        using System.Threading.Tasks;
        using CommunityToolkit.Mvvm.Input;

        public partial class Vm
        {
            public Vm()
            {
                Dirty = true;
            }

            public bool Dirty { get; set; }

            public bool CanClose => !Dirty;

            /// <summary>Saves.</summary>
            [RelayCommand(CanExecute = nameof(CanSave))]
            private void Save() { }

            private bool CanSave() => Dirty;

            [RelayCommand]
            private async Task LoadAsync(CancellationToken ct) => await Task.Delay(1, ct);

            [RelayCommand]
            void Open(string? path) { }

            [RelayCommand(CanExecute = nameof(CanClose))]
            private void OnClose() { }

            public void Use() { SaveCommand.Execute(null); LoadCommand.Execute(null); OpenCommand.Execute("x"); CloseCommand.Execute(null); }
        }
        """,
        Generated);

    private const string Custom = """

        public class DelegateCommand : ICommand
        {
            private readonly Action<object?> _run;
            private readonly Func<bool>? _can;
            public DelegateCommand(Action<object?> run, Func<bool>? can = null) { _run = run; _can = can; }
            public event EventHandler? CanExecuteChanged;
            public bool CanExecute(object? p) => _can?.Invoke() != false;
            public void Execute(object? p) => _run(p);
            public void Raise() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
        }
        """;

    private const string CustomSource = """
        using System;
        using System.Windows.Input;

        public class Vm
        {
            private DelegateCommand? _saveCommand;
            private DelegateCommand? _exitCommand;
            public ICommand {|PTK041:SaveCommand|} => _saveCommand ??= new DelegateCommand(_ => Save());
            public ICommand {|PTK041:ExitCommand|} => _exitCommand ??= new DelegateCommand(Exit, CanExit);
            private void Save() { }
            private void Exit(object? p) { }
            private bool CanExit() => true;
        }
        """ + Custom;

    [Fact]
    public Task Custom_command_classes_are_fixed_without_CanExecute() => Fix(
        CustomSource,
        """
        using System;
        using System.Windows.Input;
        using CommunityToolkit.Mvvm.Input;

        public partial class Vm
        {
            private DelegateCommand? _exitCommand;
            public ICommand {|PTK041:ExitCommand|} => _exitCommand ??= new DelegateCommand(Exit, CanExit);
            [RelayCommand]
            private void Save() { }
            private void Exit(object? p) { }
            private bool CanExit() => true;
        }
        """ + Custom,
        Generated);

    [Fact]
    public Task Custom_command_classes_with_CanExecute_need_aggressive_mode() => Fix(
        CustomSource,
        """
        using System;
        using System.Windows.Input;
        using CommunityToolkit.Mvvm.Input;

        public partial class Vm
        {
            [RelayCommand]
            private void Save() { }
            [RelayCommand(CanExecute = nameof(CanExit))]
            private void Exit(object? p) { }
            private bool CanExit() => true;
        }
        """ + Custom,
        Aggressive with { Generators = true });

    [Fact]
    public Task Custom_command_used_in_the_class_gets_a_hint() => Check("""
        using System;
        using System.Windows.Input;
        public class Vm
        {
            private DelegateCommand? _saveCommand;
            public ICommand {|PTK041:SaveCommand|} => _saveCommand ??= new DelegateCommand(_ => Save());
            private void Save() { ((DelegateCommand)SaveCommand).Raise(); }
        }
        """ + Custom);

    [Fact]
    public Task Ignores_commands_that_cannot_be_generated() => Check("""
        using System.Windows.Input;
        using CommunityToolkit.Mvvm.Input;
        interface IVm { ICommand SaveCommand { get; } }
        class Impl : IVm { private ICommand? _c; public ICommand SaveCommand => _c ??= new RelayCommand(Save); void Save() { } }
        class Vm
        {
            private ICommand? _a, _b;
            private ICommand? _c;
            private ICommand? _d;
            private ICommand? _e;
            private ICommand? _f;
            public ICommand OtherCommand => _c ??= new RelayCommand(Save);
            public ICommand LambdaCommand => _d ??= new RelayCommand(() => { Save(); Save(); });
            public ICommand OverCommand => _e ??= new RelayCommand(Over);
            public ICommand FreshCommand => new RelayCommand(Fresh);
            public ICommand UsedCommand => _f ??= new RelayCommand(Used);
            void Save() { }
            void Over() { }
            void Over(int x) { }
            void Fresh() { }
            void Used() { _f = null; }
        }
        """);

    [Fact]
    public Task Silent_without_the_toolkit() => Check(
        "using System.Windows.Input; class Vm { ICommand _c; public ICommand SaveCommand { get { return _c; } } }", Target.Net472);
}
