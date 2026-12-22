using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK090: immutable data class → <c>record</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK090_DtoToRecordAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK090)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.LanguageVersion < LanguageVersion.CSharp9 || !capabilities.HasType("System.Runtime.CompilerServices.IsExternalInit"))
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                var type = (ClassDeclarationSyntax)c.Node;
                if (RecordCandidate.TryMatch(type, c.SemanticModel, c.CancellationToken) is not { } candidate)
                    return;

                var name = type.Identifier.ValueText;
                var mode = PuthukkonOptions.For(c.Options, type.SyntaxTree).Mode;
                var suffix = !candidate.IsPlain
                    ? Suffix.NoFix("its members carry comments, attributes or default values")
                    : mode == PuthukkonMode.Conservative || !candidate.HasValueEquality && mode != PuthukkonMode.Aggressive
                        ? Suffix.NoFix("a record would compare by value")
                        : IsSubclassedOrUsesNamedArguments(c.Compilation, name, c.CancellationToken)
                            ? Suffix.NoFix("it is derived from or created with named arguments")
                            : Suffix.None;
                c.ReportDiagnostic(Finding(type.Identifier.GetLocation(), suffix.Length == 0 ? "Record" : null, [name, suffix]));
            },
            SyntaxKind.ClassDeclaration);
    }

    // Name-based and conservative, like SyntaxQueries.NamesUsedWithoutCall.
    private static bool IsSubclassedOrUsesNamedArguments(Compilation compilation, string name, CancellationToken ct)
    {
        foreach (var tree in compilation.SyntaxTrees)
        {
            foreach (var node in tree.GetRoot(ct).DescendantNodes())
            {
                switch (node)
                {
                    case BaseTypeSyntax { Type: var type } when RightmostName(type) == name:
                        return true;
                    case ObjectCreationExpressionSyntax { ArgumentList: { } list } creation
                        when RightmostName(creation.Type) == name && list.Arguments.Any(a => a.NameColon is not null):
                        return true;
                    case ImplicitObjectCreationExpressionSyntax { ArgumentList: var list } when list.Arguments.Any(a => a.NameColon is not null):
                        return true;
                }
            }
        }

        return false;
    }

    private static string? RightmostName(TypeSyntax type) => type switch
    {
        SimpleNameSyntax s => s.Identifier.ValueText,
        QualifiedNameSyntax q => q.Right.Identifier.ValueText,
        AliasQualifiedNameSyntax a => a.Name.Identifier.ValueText,
        _ => null,
    };
}
