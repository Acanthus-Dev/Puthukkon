using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK062: System.Data.SqlClient → Microsoft.Data.SqlClient.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK062_SqlClientNamespaceAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK062)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Data.SqlClient.SqlConnection"))
            return;

        var hasPackage = capabilities.HasType("Microsoft.Data.SqlClient.SqlConnection");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var directive = (UsingDirectiveSyntax)c.Node;
                if (directive.Alias is not null || directive.Name?.ToString() is not ("System.Data.SqlClient" or "global::System.Data.SqlClient"))
                    return;

                var canFix = hasPackage && PuthukkonOptions.For(c.Options, directive.SyntaxTree).IsAggressive;
                var suffix = canFix ? Suffix.None : hasPackage ? Suffix.BehaviourNote : Suffix.AddPackage("Microsoft.Data.SqlClient");
                c.ReportDiagnostic(Finding(directive.GetLocation(), canFix ? "Using" : null, [suffix]));
            },
            SyntaxKind.UsingDirective);
    }
}
