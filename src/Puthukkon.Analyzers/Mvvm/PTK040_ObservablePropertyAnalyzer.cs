using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;
using Puthukkon.Core.Mvvm;

namespace Puthukkon.Analyzers.Mvvm;

/// <summary>PTK040: property with change notification boilerplate → <c>[ObservableProperty]</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK040_ObservablePropertyAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK040)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!MvvmToolkit.HasObservableProperty(capabilities))
            return;

        var hasPartialProperties = MvvmToolkit.HasPartialProperties(capabilities);
        context.RegisterSyntaxNodeAction(c => Analyze(c, hasPartialProperties), SyntaxKind.PropertyDeclaration);
    }

    private void Analyze(SyntaxNodeAnalysisContext context, bool hasPartialProperties)
    {
        var (model, ct) = (context.SemanticModel, context.CancellationToken);
        if (ObservablePropertyCandidate.TryMatch((PropertyDeclarationSyntax)context.Node, model, ct) is not { } candidate)
            return;

        var type = (ClassDeclarationSyntax)candidate.Property.Parent!;
        var symbol = candidate.FieldSymbol.ContainingType;
        var options = PuthukkonOptions.For(context.Options, type.SyntaxTree);

        var suffix = Suffix.None;
        if (!candidate.HasGeneratedShape)
            suffix = Suffix.NoFix("the generated property would have a different name or accessibility");
        else if (!MvvmToolkit.IsObservable(symbol) && NotifierConversion.TryCreate(type, symbol, model, ct) is null)
            suffix = Suffix.NoFix("the class has its own INotifyPropertyChanged base or helpers");
        else if (!candidate.ComparesLikeGenerated && !options.IsAggressive)
            suffix = Suffix.NoFix("the generated setter would skip unchanged values differently");

        var usePartial = hasPartialProperties && options.MvvmStyle == MvvmStyle.PartialProperty
            && candidate.Field.Declaration.Variables[0].Initializer is null && candidate.Field.AttributeLists.Count == 0
            && !SyntaxQueries.References(type, candidate.FieldSymbol, model, ct).Any(r => !candidate.Property.Span.Contains(r.Span));
        context.ReportDiagnostic(Finding(
            candidate.Property.Identifier.GetLocation(),
            suffix.Length > 0 ? null : usePartial ? "PartialProperty" : "Field",
            [candidate.Property.Identifier.ValueText, suffix]));
    }
}
