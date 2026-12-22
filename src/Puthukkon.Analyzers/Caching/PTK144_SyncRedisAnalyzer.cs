using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Caching;

/// <summary>PTK144: Synchronous Redis calls in async methods → async overloads.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK144_SyncRedisAnalyzer() : AsyncCounterpartAnalyzer(
    Descriptors.PTK144, ["StackExchange.Redis.IDatabase", "StackExchange.Redis.IServer", "StackExchange.Redis.ISubscriber"]);
