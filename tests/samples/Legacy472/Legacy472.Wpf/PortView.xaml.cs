using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace Legacy472.Wpf
{
    public partial class PortView : UserControl
    {
        public PortView()
        {
            InitializeComponent();
        }

        // Event handlers are the one place where async void is right.
        private async void OnRefresh(object sender, RoutedEventArgs e)
        {
            await Task.Yield();
        }
    }
}
