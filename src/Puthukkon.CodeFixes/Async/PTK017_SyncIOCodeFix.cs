using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK017: Synchronous I/O in async methods → async overload.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK017_SyncIOCodeFix)), Shared]
public sealed class PTK017_SyncIOCodeFix() : AwaitCounterpartCodeFix("PTK017", FixResources.PTK017_Fix);
