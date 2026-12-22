using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;

namespace Puthukkon.CodeFixes.IO;

/// <summary>Fixes PTK282: Directory.GetFiles in loops → EnumerateFiles.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK282_GetFilesCodeFix)), Shared]
public sealed class PTK282_GetFilesCodeFix() : PuthukkonCodeFixProvider("PTK282", FixResources.PTK282_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var call = node.FirstAncestorOrSelf<InvocationExpressionSyntax>()!;
        var name = ((MemberAccessExpressionSyntax)call.Expression).Name;
        context.Editor.ReplaceNode(name, SyntaxFactory.IdentifierName(diagnostic.Properties[DiagnosticProperties.Name]!).WithTriviaFrom(name));
    }
}
