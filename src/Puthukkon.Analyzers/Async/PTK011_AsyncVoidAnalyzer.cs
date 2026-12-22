using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Async;

/// <summary>PTK011: <c>async void</c> → <c>async Task</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK011_AsyncVoidAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK011)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var eventArgs = capabilities.GetType("System.EventArgs");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var (modifiers, returnType, identifier) = c.Node switch
                {
                    MethodDeclarationSyntax m => (m.Modifiers, m.ReturnType, m.Identifier),
                    LocalFunctionStatementSyntax l => (l.Modifiers, l.ReturnType, l.Identifier),
                    _ => default,
                };
                if (!modifiers.Any(SyntaxKind.AsyncKeyword) || returnType is not PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.VoidKeyword })
                    return;
                if (c.SemanticModel.GetDeclaredSymbol(c.Node, c.CancellationToken) is not IMethodSymbol method
                    || method.HasFixedSignature() || IsEventHandler(method, eventArgs)
                    || method.IsPartialDefinition || method.PartialDefinitionPart is not null)
                {
                    return;
                }

                // As a delegate the method must keep returning void. Method groups are found by name across the project.
                var isDelegate = SyntaxQueries.IsUsedAsMethodGroup(c.Compilation, method.Name, c.CancellationToken);
                c.ReportDiagnostic(Finding(identifier.GetLocation(), isDelegate ? null : "Task", [method.Name]));
            },
            SyntaxKind.MethodDeclaration, SyntaxKind.LocalFunctionStatement);
    }

    private static bool IsEventHandler(IMethodSymbol method, INamedTypeSymbol? eventArgs) =>
        method.Parameters.Length == 2
        && (method.Parameters[1].Type.IsOrInherits(eventArgs) || method.Parameters[1].Type.Name.EndsWith("EventArgs", StringComparison.Ordinal));
}
