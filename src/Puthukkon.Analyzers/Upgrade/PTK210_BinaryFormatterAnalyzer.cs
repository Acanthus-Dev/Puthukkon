using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK210: BinaryFormatter → System.Text.Json or another serializer.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK210_BinaryFormatterAnalyzer() : UsageAnalyzer(
    Descriptors.PTK210,
    Usage.New("System.Runtime.Serialization.Formatters.Binary.BinaryFormatter"), Usage.New("System.Runtime.Serialization.Formatters.Soap.SoapFormatter"))
{
    protected override bool SkipObsolete => true;
}
