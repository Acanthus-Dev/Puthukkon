using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK172: Static lookup tables → FrozenDictionary / FrozenSet.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK172_FrozenLookupAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK172)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Collections.Frozen.FrozenDictionary`2"))
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var field = (FieldDeclarationSyntax)c.Node;
                if (!field.Modifiers.Any(SyntaxKind.StaticKeyword) || !field.Modifiers.Any(SyntaxKind.ReadOnlyKeyword) || field.Declaration.Variables.Count != 1
                    || field.Declaration.Variables[0] is not { Initializer.Value: BaseObjectCreationExpressionSyntax { Initializer.Expressions.Count: > 0 } } variable
                    || c.SemanticModel.GetDeclaredSymbol(variable, c.CancellationToken) is not IFieldSymbol { DeclaredAccessibility: Accessibility.Private } symbol
                    || symbol.ContainingType.DeclaringSyntaxReferences.Length != 1)
                {
                    return;
                }

                var replacement = symbol.Type.IsNamed("System.Collections.Generic", "Dictionary") ? "FrozenDictionary" : symbol.Type.IsNamed("System.Collections.Generic", "HashSet") ? "FrozenSet" : null;
                if (replacement is null)
                    return;

                var uses = SyntaxQueries.References(field.Ancestors().OfType<TypeDeclarationSyntax>().Last(), symbol, c.SemanticModel, c.CancellationToken).ToList();
                if (uses.Count > 0 && uses.All(IsLookup))
                    c.ReportDiagnostic(Finding(variable.Identifier.GetLocation(), null, [symbol.Name, replacement]));
            },
            SyntaxKind.FieldDeclaration);
    }

    private static bool IsLookup(IdentifierNameSyntax use)
    {
        ExpressionSyntax target = use.Parent is MemberAccessExpressionSyntax qualified && qualified.Name == use ? qualified : use;
        return target.Parent switch
        {
            MemberAccessExpressionSyntax access => access.Name.Identifier.ValueText is "TryGetValue" or "ContainsKey" or "Contains" or "Count" or "GetValueOrDefault",
            ElementAccessExpressionSyntax element => element.Expression == target && element.Parent is not AssignmentExpressionSyntax { Left: var left } || element.Parent is AssignmentExpressionSyntax a && a.Right == element,
            _ => false,
        };
    }
}
