using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK046Tests : HintTests<PTK046_DataErrorInfoAnalyzer>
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
