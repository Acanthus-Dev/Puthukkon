using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Json;

/// <summary>PTK053: Reflection-based System.Text.Json in loops → source-generated context.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK053_ReflectionInLoopAnalyzer() : UsageAnalyzer(Descriptors.PTK053, Usage.Call("System.Text.Json.JsonSerializer", "Serialize", "Deserialize", "SerializeAsync", "DeserializeAsync"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) =>
        capabilities.HasType("System.Text.Json.Serialization.JsonSerializerContext") && capabilities.LanguageVersion >= LanguageVersion.CSharp9;

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        operation.IsInLoop() && !((IInvocationOperation)operation).TargetMethod.Parameters.Any(p => p.Type.Name is "JsonTypeInfo" or "JsonSerializerContext");
}
