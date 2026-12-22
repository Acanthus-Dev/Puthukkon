using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.CodeFixes;

namespace Puthukkon.CodeFixes.Json;

/// <summary>Fixes PTK052: JavaScriptSerializer / DataContractJsonSerializer → System.Text.Json.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK052_LegacySerializerCodeFix)), Shared]
public sealed class PTK052_LegacySerializerCodeFix() : PuthukkonCodeFixProvider("PTK052", FixResources.PTK052_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var creation = node.FirstAncestorOrSelf<ObjectCreationExpressionSyntax>()!;
        context.TrimUsing("System.Web.Script.Serialization");
        context.Editor.ReplaceNode(creation, context.TypeName("System.Text.Json", "JsonSerializer").WithTriviaFrom(creation));
    }
}
