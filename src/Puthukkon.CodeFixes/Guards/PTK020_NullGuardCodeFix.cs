using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Fixes PTK020: replaces a manual null guard with the <c>ArgumentNullException</c> throw helper.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK020_NullGuardCodeFix)), Shared]
public sealed class PTK020_NullGuardCodeFix() : ThrowHelperCodeFix("PTK020", FixResources.PTK020_Fix, "ArgumentNullException");
