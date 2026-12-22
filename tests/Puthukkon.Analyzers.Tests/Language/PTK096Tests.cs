using System.Threading.Tasks;
using Puthukkon.Analyzers.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK096Tests : HintTests<PTK096_DateOnlyPropertyAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.ComponentModel.DataAnnotations;
        class C
        {
            public DateTime {|PTK096:BirthDate|} { get; set; }
            [DataType(DataType.Date)] public DateTime? {|PTK096:Start|} { get; set; }
            public DateTime Created { get; set; }
            public string Birthday { get; set; }
        }
        """;
}
