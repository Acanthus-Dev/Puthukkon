using System.Threading.Tasks;
using Puthukkon.Analyzers.Mvvm;

namespace Puthukkon.Analyzers.Tests.Mvvm;

public class PTK047Tests : HintTests<PTK047_CustomMessengerAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.Collections.Generic;
        class {|PTK047:Messenger|}
        {
            private readonly Dictionary<Type, List<Delegate>> _handlers = new();
            public void Subscribe<T>(Action<T> a) { }
            public void Publish<T>(T m) { }
        }
        class Registry { private readonly Dictionary<Type, object> _map = new(); public void Register(object o) { } }
        """;
}
