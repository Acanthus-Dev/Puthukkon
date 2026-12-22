using System.Collections.Generic;
using System.Composition;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeFixes;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Puthukkon.Core;
using Puthukkon.Core.Mvvm;

namespace Puthukkon.CodeFixes.Mvvm;

/// <summary>Fixes PTK040: lets the toolkit generate the property from its field, or from a partial property.</summary>
[ExportCodeFixProvider(LanguageNames.CSharp, Name = nameof(PTK040_ObservablePropertyCodeFix)), Shared]
public sealed class PTK040_ObservablePropertyCodeFix() : PuthukkonCodeFixProvider("PTK040", FixResources.PTK040_Fix)
{
    /// <inheritdoc />
    protected override void Apply(FixContext context, Diagnostic diagnostic, SyntaxNode node)
    {
        if (node.FirstAncestorOrSelf<PropertyDeclarationSyntax>() is not { } property
            || ObservablePropertyCandidate.TryMatch(property, context.Model, context.CancellationToken) is not { } candidate)
        {
            return;
        }

        var newline = FixSyntax.NewLine(context.Root);
        var attributes = new List<string> { "ObservableProperty" };
        attributes.AddRange(candidate.AlsoNotify.Select(n => $"NotifyPropertyChangedFor(nameof({n}))"));
        attributes.AddRange(candidate.Commands.Select(n => $"NotifyCanExecuteChangedFor(nameof({n}))"));

        var type = (ClassDeclarationSyntax)property.Parent!;
        ConvertType(context, type, candidate.FieldSymbol.ContainingType);

        if (diagnostic.Properties[DiagnosticProperties.Fix] == "PartialProperty")
        {
            context.Editor.RemoveNode(candidate.Field, SyntaxRemoveOptions.KeepNoTrivia);
            var accessors = SyntaxFactory.AccessorList(SyntaxFactory.List(new[] { SyntaxKind.GetAccessorDeclaration, SyntaxKind.SetAccessorDeclaration }
                .Select(k => SyntaxFactory.AccessorDeclaration(k).WithSemicolonToken(SyntaxFactory.Token(SyntaxKind.SemicolonToken)).WithTrailingTrivia(SyntaxFactory.Space))));
            accessors = accessors.WithOpenBraceToken(accessors.OpenBraceToken.WithTrailingTrivia(SyntaxFactory.Space));
            var partial = FixSyntax.WithModifier(property, SyntaxKind.PartialKeyword)
                .WithIdentifier(property.Identifier.WithTrailingTrivia(SyntaxFactory.Space))
                .WithAccessorList(accessors.WithTrailingTrivia(property.GetTrailingTrivia()))
                .WithLeadingTrivia(FixSyntax.MergeLeading([property, candidate.Field]));
            context.Editor.ReplaceNode(property, FixSyntax.WithAttributes(partial, attributes, newline));
            return;
        }

        // Attributes of the property move to the generated one.
        foreach (var list in property.AttributeLists)
            attributes.AddRange(list.Attributes.Select(a => "property: " + a.WithoutTrivia()));

        var field = candidate.Field.WithLeadingTrivia(FixSyntax.MergeLeading([candidate.Field, property]));
        context.Editor.ReplaceNode(candidate.Field, FixSyntax.WithAttributes(field, attributes, newline));
        context.Editor.RemoveNode(property, SyntaxRemoveOptions.KeepNoTrivia);
    }

    private static void ConvertType(FixContext context, ClassDeclarationSyntax type, INamedTypeSymbol symbol)
    {
        context.AddUsing(MvvmToolkit.ComponentModel);
        var isFirst = type.BaseList is { } bases && context.Once(bases);
        if (isFirst && !MvvmToolkit.IsObservable(symbol)
            && NotifierConversion.TryCreate(type, symbol, context.Model, context.CancellationToken) is { } conversion)
        {
            foreach (var member in conversion.Removed)
                context.Editor.RemoveNode(member, SyntaxRemoveOptions.KeepNoTrivia);

            var baseList = type.BaseList!;
            var notifier = baseList.Types.First(t => context.Model.GetTypeInfo(t.Type, context.CancellationToken).Type.IsNamed("System.ComponentModel", "INotifyPropertyChanged"));
            if (conversion.UseAttribute)
            {
                context.Editor.ReplaceNode(baseList, RemoveBase(baseList, notifier));
                context.Editor.ReplaceNode(type, (current, _) => FixSyntax.WithAttributes((ClassDeclarationSyntax)current, ["INotifyPropertyChanged"], FixSyntax.NewLine(context.Root)));
            }
            else
            {
                // The base class has to come first.
                var observable = SyntaxFactory.SimpleBaseType(SyntaxFactory.IdentifierName("ObservableObject"));
                var types = baseList.Types.Count == 1 ? default : RemoveBase(baseList, notifier).Types;
                var list = types.Count == 0
                    ? SyntaxFactory.SingletonSeparatedList<BaseTypeSyntax>(observable.WithTriviaFrom(notifier))
                    : types.Insert(0, observable);
                if (types.Count > 0)
                    list = list.ReplaceSeparator(list.GetSeparator(0), SyntaxFactory.Token(SyntaxKind.CommaToken).WithTrailingTrivia(SyntaxFactory.Space));
                context.Editor.ReplaceNode(baseList, baseList.WithTypes(list));
            }

            context.TrimUsing("System.ComponentModel");
            context.TrimUsing("System.Runtime.CompilerServices");
            context.TrimUsing("System.Collections.Generic");
        }

        context.MakePartial(type);
    }

    private static BaseListSyntax RemoveBase(BaseListSyntax list, BaseTypeSyntax type)
    {
        var last = list.Types.Last();
        var types = list.Types.Remove(type);
        if (type == last && types.Count > 0)
            types = types.Replace(types.Last(), types.Last().WithTrailingTrivia(type.GetTrailingTrivia()));
        return list.WithTypes(types);
    }
}
