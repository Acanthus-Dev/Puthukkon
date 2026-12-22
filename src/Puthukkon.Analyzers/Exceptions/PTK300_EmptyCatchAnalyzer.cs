using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Exceptions;

/// <summary>PTK300: Empty catch-all blocks → log, handle or rethrow.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK300_EmptyCatchAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK300)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var exception = capabilities.GetType("System.Exception");
        var system = capabilities.GetType("System.SystemException");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var clause = (CatchClauseSyntax)c.Node;
                if (clause.Filter is not null || clause.Block.Statements.Count > 0
                    || clause.DescendantTrivia().Any(t => t.IsKind(SyntaxKind.SingleLineCommentTrivia) || t.IsKind(SyntaxKind.MultiLineCommentTrivia)))
                {
                    return;
                }

                var type = clause.Declaration is { } declaration ? c.SemanticModel.GetTypeInfo(declaration.Type, c.CancellationToken).Type : exception;
                if (type.Is(exception) || type.Is(system))
                    c.ReportDiagnostic(Finding(clause.CatchKeyword.GetLocation(), null, []));
            },
            SyntaxKind.CatchClause);
    }
}
