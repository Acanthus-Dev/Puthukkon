using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Caching;

/// <summary>Fixes PTK144: Synchronous Redis calls in async methods → async overloads.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK144_SyncRedisCodeFix)), Shared]
public sealed class PTK144_SyncRedisCodeFix() : AwaitCounterpartCodeFix("PTK144", FixResources.PTK144_Fix);
