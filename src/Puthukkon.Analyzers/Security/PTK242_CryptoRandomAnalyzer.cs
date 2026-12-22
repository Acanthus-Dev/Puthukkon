using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Security;

/// <summary>PTK242: RNGCryptoServiceProvider → RandomNumberGenerator.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK242_CryptoRandomAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK242)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Security.Cryptography.RNGCryptoServiceProvider") is not { } provider || provider.HasAttribute("System", "ObsoleteAttribute"))
            return;

        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!creation.Type.Is(provider))
                    return;

                var canFix = creation.Arguments.IsEmpty && creation.Syntax is ObjectCreationExpressionSyntax syntax && (IsLocal(syntax) || !IsConverted(creation, provider));
                c.ReportDiagnostic(Finding(creation.Syntax.GetLocation(), canFix ? "Create" : null, [canFix ? Suffix.None : Suffix.NoFix("the type is part of a declaration")]));
            },
            OperationKind.ObjectCreation);
    }

    private static bool IsLocal(ObjectCreationExpressionSyntax creation) =>
        creation.Parent is EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax or UsingStatementSyntax } } };

    // Fields, arguments and return values of the base class accept the new value as it is.
    private static bool IsConverted(IObjectCreationOperation creation, INamedTypeSymbol provider) => creation.Parent switch
    {
        IConversionOperation conversion => conversion.Type.Is(provider),
        IInvocationOperation => false,
        _ => true,
    };
}
