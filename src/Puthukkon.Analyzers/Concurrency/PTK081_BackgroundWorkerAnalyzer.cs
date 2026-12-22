using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK081: BackgroundWorker → async/await and IProgress.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK081_BackgroundWorkerAnalyzer() : UsageAnalyzer(Descriptors.PTK081, Usage.New("System.ComponentModel.BackgroundWorker"));
