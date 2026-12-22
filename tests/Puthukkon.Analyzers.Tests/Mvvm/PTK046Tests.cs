using System.Threading.Tasks;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK046Tests : TableRuleTests
{
    protected override string Positive =>
        """
        using System;
        using System.Collections;
        using System.ComponentModel;
        class {|PTK046:Vm|} : INotifyDataErrorInfo
        {
            public bool HasErrors => false;
            public event EventHandler<DataErrorsChangedEventArgs> ErrorsChanged;
            public IEnumerable GetErrors(string n) => null;
        }
        class Derived : Vm { }
        class Good : CommunityToolkit.Mvvm.ComponentModel.ObservableValidator { }
        """;
}
