using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;
using Puthukkon.CodeFixes.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK092Tests : RuleTests<PTK092_TupleClassAnalyzer, PTK092_TupleClassCodeFix>
{
    protected override string Positive =>
        """
        using System;
        class C { private {|PTK092:Tuple<int, int>|} M(int a, int b) => Tuple.Create(a, b); }
        """;

    [Fact]
    public Task Uses_value_tuples() => Fix(
        """
        using System;

        class C
        {
            private int _count;

            private {|PTK092:Tuple<string, int>|} Find(string name)
            {
                if (name == "")
                    return Tuple.Create(name, _count); // none
                return new Tuple<string, int>(name, _count);
            }

            private {|PTK092:Tuple<int, int>|} Mixed() => Tuple.Create(1, 2);

            private {|PTK092:Tuple<int, int>|} Keyword(int _class) => Tuple.Create(_class, 2);

            public {|PTK092:Tuple<int, int>|} Open() => Tuple.Create(1, 2);

            private {|PTK092:Tuple<int, int>|} Passed() => Tuple.Create(1, 2);

            int Use()
            {
                var x = Find("a");
                Console.WriteLine(Passed());
                return x.Item2 + Mixed().Item1 + Keyword(1).Item1;
            }
        }
        """,
        """
        using System;

        class C
        {
            private int _count;

            private (string name, int count) Find(string name)
            {
                if (name == "")
                    return (name, _count); // none
                return (name, _count);
            }

            private (int, int) Mixed() => (1, 2);

            private (int, int) Keyword(int _class) => (_class, 2);

            public {|PTK092:Tuple<int, int>|} Open() => Tuple.Create(1, 2);

            private {|PTK092:Tuple<int, int>|} Passed() => Tuple.Create(1, 2);

            int Use()
            {
                var x = Find("a");
                Console.WriteLine(Passed());
                return x.Item2 + Mixed().Item1 + Keyword(1).Item1;
            }
        }
        """);
}
