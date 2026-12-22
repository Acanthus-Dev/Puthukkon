using System.Collections.Generic;
using System.Threading.Tasks;
using Legacy472.Wpf;
using Xunit;

namespace Legacy472.Tests
{
    public class PortViewModelTests
    {
        [Fact]
        public void Name_raises_property_changed_once()
        {
            var model = new PortViewModel();
            var changes = new List<string>();
            model.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            model.Name = "Oslo";
            model.Name = "Oslo";

            Assert.Equal(new[] { "Name" }, changes);
        }

        [Fact]
        public void Save_needs_a_name()
        {
            var model = new PortViewModel();
            Assert.False(model.SaveCommand.CanExecute(null));

            model.Name = "Oslo";
            Assert.True(model.SaveCommand.CanExecute(null));
            model.SaveCommand.Execute(null);

            Assert.Equal(1, model.Saved);
        }

        [Fact]
        public async Task Refresh_toggles_busy()
        {
            var model = new PortViewModel();
            var changes = new List<string>();
            model.PropertyChanged += (_, e) => changes.Add(e.PropertyName);

            await model.RefreshCommand.ExecuteAsync(null);

            Assert.Equal(new[] { "IsBusy", "IsBusy" }, changes);
        }
    }
}
