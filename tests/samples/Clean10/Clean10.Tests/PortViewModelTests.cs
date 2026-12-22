using Clean10;
using Xunit;

namespace Clean10.Tests;

public class PortViewModelTests
{
    [Fact]
    public void Save_needs_a_name()
    {
        var model = new PortViewModel();
        Assert.False(model.SaveCommand.CanExecute(null));

        model.Name = "Oslo";
        model.SaveCommand.Execute(null);

        Assert.Equal(1, model.Saved);
    }
}
