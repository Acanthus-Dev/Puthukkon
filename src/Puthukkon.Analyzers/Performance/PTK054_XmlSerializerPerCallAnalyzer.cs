using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK054: new XmlSerializer(type, extraTypes) per call → cached instance.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK054_XmlSerializerPerCallAnalyzer() : UsageAnalyzer(Descriptors.PTK054, Usage.New("System.Xml.Serialization.XmlSerializer"))
{
    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        operation is IObjectCreationOperation { Constructor.Parameters: var parameters }
        && !(parameters.Length == 1 && parameters[0].Type.Name is "Type" or "XmlTypeMapping") && !(parameters.Length == 2 && parameters[1].Type.SpecialType == SpecialType.System_String)
        && Lifetime.IsPerCall(operation, containing, null);
}
