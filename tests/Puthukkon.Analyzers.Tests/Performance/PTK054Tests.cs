using System.Threading.Tasks;
using Puthukkon.Analyzers.Performance;

namespace Puthukkon.Analyzers.Tests.Performance;

public class PTK054Tests : HintTests<PTK054_XmlSerializerPerCallAnalyzer>
{
    protected override string Positive =>
        """
        using System;
        using System.Xml.Serialization;
        class C
        {
            static readonly XmlSerializer Shared = new XmlSerializer(typeof(C), new Type[0]);
            void M() { var s = {|PTK054:new XmlSerializer(typeof(C), new[] { typeof(int) })|}; var a = new XmlSerializer(typeof(C)); var b = new XmlSerializer(typeof(C), "ns"); }
        }
        """;
}
