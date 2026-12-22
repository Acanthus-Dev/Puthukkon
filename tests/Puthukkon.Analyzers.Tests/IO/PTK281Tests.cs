using System.Threading.Tasks;
using Puthukkon.Analyzers.IO;

namespace Puthukkon.Analyzers.Tests.IO;

public class PTK281Tests : HintTests<PTK281_TempFolderAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.IO;
        class C
        {
            string a = {|PTK281:Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString())|};
            string b = {|PTK281:Path.Combine(Path.GetTempPath(), Path.GetRandomFileName())|};
            string c = Path.Combine(Path.GetTempPath(), "ports");
        }
        """;
}
