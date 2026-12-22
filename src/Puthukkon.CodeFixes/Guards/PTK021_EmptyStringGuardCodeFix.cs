using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Guards;

/// <summary>Fixes PTK021: replaces a manual empty-string guard with the <c>ArgumentException</c> throw helper.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK021_EmptyStringGuardCodeFix)), Shared]
public sealed class PTK021_EmptyStringGuardCodeFix() : ThrowHelperCodeFix("PTK021", FixResources.PTK021_Fix, "ArgumentException");
