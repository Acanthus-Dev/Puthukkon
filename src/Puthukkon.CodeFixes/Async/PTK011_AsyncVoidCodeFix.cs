using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.CodeFixes.Async;

/// <summary>Fixes PTK011: changes the return type of an async method from <c>void</c> to <c>Task</c>.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK011_AsyncVoidCodeFix)), Shared]
public sealed class PTK011_AsyncVoidCodeFix() : PuthukkonCodeFixProvider("PTK011", FixResources.PTK011_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        var returnType = node switch
        {
            MethodDeclarationSyntax m => m.ReturnType,
            LocalFunctionStatementSyntax l => l.ReturnType,
            _ => null,
        };
        if (returnType is not null)
            context.Editor.ReplaceNode(returnType, context.TypeName("System.Threading.Tasks", "Task").WithTriviaFrom(returnType));
    }
}
