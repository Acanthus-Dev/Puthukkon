using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Fixes PTK022: replaces a manual range guard with the <c>ArgumentOutOfRangeException</c> throw helper.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK022_RangeGuardCodeFix)), Shared]
public sealed class PTK022_RangeGuardCodeFix() : ThrowHelperCodeFix("PTK022", FixResources.PTK022_Fix, "ArgumentOutOfRangeException");
