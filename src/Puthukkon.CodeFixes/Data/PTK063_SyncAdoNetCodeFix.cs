using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Data;

/// <summary>Fixes PTK063: Synchronous ADO.NET calls in async methods → async overloads.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK063_SyncAdoNetCodeFix)), Shared]
public sealed class PTK063_SyncAdoNetCodeFix() : AwaitCounterpartCodeFix("PTK063", FixResources.PTK063_Fix);
