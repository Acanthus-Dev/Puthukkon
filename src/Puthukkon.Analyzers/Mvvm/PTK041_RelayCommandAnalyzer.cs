using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;
using Puthukkon.Core.Mvvm;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK041: hand-written command property → <c>[RelayCommand]</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK041_RelayCommandAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK041)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!MvvmToolkit.HasRelayCommand(capabilities))
            return;

        context.RegisterSyntaxNodeAction(
            c =>
            {
                if (RelayCommandCandidate.TryMatch((PropertyDeclarationSyntax)c.Node, c.SemanticModel, c.CancellationToken) is not { } candidate)
                    return;

                var suffix = Suffix.None;
                if (candidate.IsCustomCommand && candidate.IsUsedInClass)
                    suffix = Suffix.NoFix("the class uses the command object itself");
                else if (candidate.IsCustomCommand && candidate.CanExecute is not null && !PuthukkonOptions.For(c.Options, c.Node.SyntaxTree).IsAggressive)
                    suffix = Suffix.NoFix("the custom command class may re-query CanExecute differently");

                c.ReportDiagnostic(Finding(
                    candidate.Property.Identifier.GetLocation(),
                    suffix.Length == 0 ? "RelayCommand" : null,
                    [candidate.Property.Identifier.ValueText, candidate.Method.Identifier.ValueText, suffix]));
            },
            SyntaxKind.PropertyDeclaration);
    }
}
