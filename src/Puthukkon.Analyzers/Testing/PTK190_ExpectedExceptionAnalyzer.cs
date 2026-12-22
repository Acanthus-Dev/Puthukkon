using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Testing;

/// <summary>PTK190: [ExpectedException] → Assert.ThrowsExactly / Assert.ThrowsException.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK190_ExpectedExceptionAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK190)
{
    private const string Assert = "Microsoft.VisualStudio.TestTools.UnitTesting.Assert";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.VisualStudio.TestTools.UnitTesting.ExpectedExceptionAttribute") is not { } expected)
            return;

        var name = capabilities.HasMember(Assert, "ThrowsExactly") ? "ThrowsExactly" : "ThrowsException";
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var attribute = (AttributeSyntax)c.Node;
                if (attribute.Parent?.Parent is not MethodDeclarationSyntax method
                    || c.SemanticModel.GetSymbolInfo(attribute, c.CancellationToken).Symbol is not IMethodSymbol constructor || !constructor.ContainingType.Is(expected))
                {
                    return;
                }

                var isAsync = method.Modifiers.Any(SyntaxKind.AsyncKeyword);
                var used = name + (isAsync ? "Async" : "");
                var canFix = attribute.ArgumentList?.Arguments is { Count: 1 } arguments && arguments[0].Expression is TypeOfExpressionSyntax && method.Body is not null && capabilities.HasMember(Assert, used)
                    && (isAsync ? method.ReturnType.ToString() != "void" : method.ReturnType is PredefinedTypeSyntax);
                c.ReportDiagnostic(Finding(attribute.GetLocation(), canFix ? "Throws" : null, [used, canFix ? Suffix.None : Suffix.NoFix("the attribute or method has a special form")], properties: (DiagnosticProperties.Name, used)));
            },
            SyntaxKind.Attribute);
    }
}
