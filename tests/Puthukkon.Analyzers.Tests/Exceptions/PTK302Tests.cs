using System.Threading.Tasks;
using Puthukkon.Analyzers.Exceptions;
using Puthukkon.CodeFixes.Exceptions;

namespace Puthukkon.Analyzers.Tests.Exceptions;

public class PTK302Tests : RuleTests<PTK302_SerializationConstructorAnalyzer, PTK302_SerializationConstructorCodeFix>
{
    protected override string Positive =>
        """
        using System;
        using System.Runtime.Serialization;
        class PortException : Exception { public PortException() { } protected {|PTK302:PortException|}(SerializationInfo i, StreamingContext c) : base(i, c) { } }
        """;

    protected override TestOptions Options => new() { Target = Target.Net472 };

    [Fact]
    public Task Removes_the_constructor() => Fix(
        """
        using System;
        using System.Runtime.Serialization;

        [Serializable]
        public class PortException : Exception
        {
            public PortException(string m) : base(m) { }

            // for remoting
            protected {|PTK302:PortException|}(SerializationInfo i, StreamingContext c) : base(i, c) { }
        }

        public class BaseException : Exception
        {
            public BaseException() { }
            protected {|PTK302:BaseException|}(SerializationInfo i, StreamingContext c) : base(i, c) { }
        }

        public class DerivedException : BaseException
        {
            private readonly int _n;
            public DerivedException() { }
            protected DerivedException(SerializationInfo i, StreamingContext c) : base(i, c) { _n = 5; }
        }
        """,
        """
        using System;
        using System.Runtime.Serialization;

        [Serializable]
        public class PortException : Exception
        {
            public PortException(string m) : base(m) { }
        }

        public class BaseException : Exception
        {
            public BaseException() { }
            protected {|PTK302:BaseException|}(SerializationInfo i, StreamingContext c) : base(i, c) { }
        }

        public class DerivedException : BaseException
        {
            private readonly int _n;
            public DerivedException() { }
            protected DerivedException(SerializationInfo i, StreamingContext c) : base(i, c) { _n = 5; }
        }
        """,
        new() { Config = ["puthukkon.mode = aggressive"], Target = Target.Net472 });

    [Fact]
    public Task Compiler_reports_it_on_modern_dotnet() => Check(
        """
        #pragma warning disable SYSLIB0051
        using System;
        using System.Runtime.Serialization;
        class PortException : Exception { public PortException() { } protected PortException(SerializationInfo i, StreamingContext c) : base(i, c) { } }
        """,
        new() { Target = Target.Net100 });
}
