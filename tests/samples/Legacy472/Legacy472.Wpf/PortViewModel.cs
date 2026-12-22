using System.Threading.Tasks;
using System.Windows.Input;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Legacy472.Wpf
{
    public partial class PortViewModel : ObservableObject
    {
        private string _name = "";
        private bool _isBusy;
        private RelayCommand _saveCommand;

        public PortViewModel()
        {
            RefreshCommand = new AsyncRelayCommand(Refresh);
        }

        public string Name
        {
            get => _name;
            set => SetProperty(ref _name, value);
        }

        public bool IsBusy
        {
            get { return _isBusy; }
            set
            {
                if (_isBusy != value)
                {
                    _isBusy = value;
                    OnPropertyChanged(nameof(IsBusy));
                }
            }
        }

        public int Saved { get; private set; }

        public ICommand SaveCommand => _saveCommand ??= new RelayCommand(Save, CanSave);

        public IAsyncRelayCommand RefreshCommand { get; }

        private void Save()
        {
            Saved++;
        }

        private bool CanSave() => Name.Length > 0;

        private async Task Refresh()
        {
            IsBusy = true;
            await Task.Yield();
            IsBusy = false;
        }
    }
}
