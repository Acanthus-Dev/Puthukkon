using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK075: Logging in loops → [LoggerMessage] methods.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK075_LoggingInLoopAnalyzer() : UsageAnalyzer(
    Descriptors.PTK075,
    Usage.Call("Microsoft.Extensions.Logging.LoggerExtensions", "Log", "LogTrace", "LogDebug", "LogInformation", "LogWarning", "LogError", "LogCritical"))
{
    protected override bool AppliesTo(CompilationCapabilities capabilities) =>
        capabilities.HasType("Microsoft.Extensions.Logging.LoggerMessageAttribute") && capabilities.LanguageVersion >= LanguageVersion.CSharp9;

    // Inside a catch block the exception costs far more than the call. Without values there is little to save.
    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        operation.IsInLoop() && !operation.Ancestors().Any(a => a is ICatchClauseOperation)
        && ((IInvocationOperation)operation).Arguments.ArgumentFor("args") is IArrayCreationOperation { Initializer.ElementValues.Length: > 0 };
}
