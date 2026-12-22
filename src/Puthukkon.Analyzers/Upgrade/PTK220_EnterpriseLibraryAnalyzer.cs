using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK220: Enterprise Library → modern equivalents.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK220_EnterpriseLibraryAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK220)
{
    private const string Root = "Microsoft.Practices.EnterpriseLibrary";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities) =>
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var directive = (UsingDirectiveSyntax)c.Node;
                if (directive.Name?.ToString() is { } name && (name == Root || name.StartsWith(Root + ".", StringComparison.Ordinal)))
                    c.ReportDiagnostic(Finding(directive.GetLocation(), null, [name]));
            },
            SyntaxKind.UsingDirective);
}
