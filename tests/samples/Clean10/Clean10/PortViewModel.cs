using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Clean10;

public sealed partial class PortViewModel : ObservableObject
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    public partial string Name { get; set; } = "";

    public int Saved { get; private set; }

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => Saved++;

    private bool CanSave() => Name.Length > 0;
}
