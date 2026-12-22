using System.Composition;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core.Mvvm;

namespace Puthukkon.CodeFixes.Mvvm;

/// <summary>Fixes PTK041: puts <c>[RelayCommand]</c> on the method and removes the hand-written command.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK041_RelayCommandCodeFix)), Shared]
public sealed class PTK041_RelayCommandCodeFix() : PuthukkonCodeFixProvider("PTK041", FixResources.PTK041_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        if (node.FirstAncestorOrSelf<PropertyDeclarationSyntax>() is not { } property
            || RelayCommandCandidate.TryMatch(property, context.Model, context.CancellationToken) is not { } candidate)
        {
            return;
        }

        var attribute = candidate.CanExecute is null ? "RelayCommand" : $"RelayCommand(CanExecute = nameof({candidate.CanExecute}))";
        context.AddUsing(MvvmToolkit.Input);
        context.TrimUsing("System.Windows.Input");
        context.Editor.ReplaceNode(
            candidate.Method,
            (current, _) => FixSyntax.WithAttributes((MethodDeclarationSyntax)current, [attribute], FixSyntax.NewLine(context.Root)));
        context.Editor.RemoveNode(property, SyntaxRemoveOptions.KeepNoTrivia);
        if (candidate.Removed is not null)
            context.Editor.RemoveNode(candidate.Removed, SyntaxRemoveOptions.KeepNoTrivia);
        context.MakePartial(property.Parent!);
    }
}
