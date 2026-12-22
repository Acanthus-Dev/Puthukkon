using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Mvvm;

/// <summary>
/// How a class with a hand-written <c>INotifyPropertyChanged</c> implementation can switch to the toolkit: which members
/// disappear, and whether it gets <c>ObservableObject</c> as base class or the <c>[INotifyPropertyChanged]</c> attribute.
/// </summary>
public sealed record NotifierConversion(bool UseAttribute, IReadOnlyList<MemberDeclarationSyntax> Removed)
{
    private static readonly HashSet<string> KnownNames =
    [
        "PropertyChanged", "PropertyChangedEventArgs", "PropertyChangedEventHandler", "Invoke", "OnPropertyChanged",
        "EqualityComparer", "Default", "Equals", "Object", "var", "System", "ComponentModel", "Collections", "Generic",
    ];

    /// <summary>Plans the conversion, or returns null when the implementation is not the usual boilerplate.</summary>
    public static NotifierConversion? TryCreate(TypeDeclarationSyntax type, INamedTypeSymbol symbol, SemanticModel model, CancellationToken ct)
    {
        if (type is not ClassDeclarationSyntax || symbol.DeclaringSyntaxReferences.Length != 1 || !MvvmToolkit.DeclaresNotifyPropertyChanged(symbol))
            return null;
        // Another observable interface or an observable base class would clash with the generated members.
        if (symbol.BaseType is { } parent && parent.AllInterfaces.Any(i => i.Name is "INotifyPropertyChanged" or "INotifyPropertyChanging")
            || symbol.AllInterfaces.Any(i => i.Name == "INotifyPropertyChanging"))
        {
            return null;
        }

        var removed = new List<MemberDeclarationSyntax>();
        EventFieldDeclarationSyntax? changed = null;
        var hasHelper = false;
        foreach (var member in type.Members)
        {
            switch (member)
            {
                case EventFieldDeclarationSyntax { Declaration.Variables: { Count: 1 } variables } e when variables[0].Identifier.ValueText == "PropertyChanged":
                    changed = e;
                    removed.Add(e);
                    break;
                case MethodDeclarationSyntax { Identifier.ValueText: "OnPropertyChanged" } m:
                    if (m.ParameterList.Parameters.Count != 1 || !IsBoilerplate(m))
                        return null;
                    hasHelper = true;
                    removed.Add(m);
                    break;
                case MethodDeclarationSyntax { Identifier.ValueText: "SetProperty" } m:
                    if (m.ParameterList.Parameters.Count != 3 || !m.ParameterList.Parameters[0].Modifiers.Any(SyntaxKind.RefKeyword) || !IsBoilerplate(m)
                        || m.ReturnType is not PredefinedTypeSyntax { Keyword.RawKind: (int)SyntaxKind.BoolKeyword })
                    {
                        return null;
                    }

                    removed.Add(m);
                    break;
            }
        }

        if (changed is null || !hasHelper)
            return null;

        // Only the class that declares an event can raise it, so nothing else may do so.
        var raisedElsewhere = type.DescendantNodes().OfType<IdentifierNameSyntax>().Any(i =>
            i.Identifier.ValueText == "PropertyChanged" && !removed.Any(r => r.Span.Contains(i.Span)) && !IsSubscription(i));
        if (raisedElsewhere)
            return null;

        return new NotifierConversion(symbol.BaseType?.SpecialType != SpecialType.System_Object, removed);
    }

    private static bool IsSubscription(IdentifierNameSyntax name)
    {
        SyntaxNode node = name.Parent is MemberAccessExpressionSyntax access && access.Name == name ? access : name;
        return node.Parent is AssignmentExpressionSyntax a && a.Left == node
            && (a.IsKind(SyntaxKind.AddAssignmentExpression) || a.IsKind(SyntaxKind.SubtractAssignmentExpression));
    }

    // Private or protected, not virtual, without comments worth keeping, and only touching the usual names.
    private static bool IsBoilerplate(MethodDeclarationSyntax method)
    {
        if (method.Modifiers.Any(m => m.IsKind(SyntaxKind.PublicKeyword) || m.IsKind(SyntaxKind.InternalKeyword) || m.IsKind(SyntaxKind.VirtualKeyword)
            || m.IsKind(SyntaxKind.OverrideKeyword) || m.IsKind(SyntaxKind.NewKeyword)))
        {
            return false;
        }

        var body = (SyntaxNode?)method.Body ?? method.ExpressionBody;
        if (body is null)
            return false;

        var known = new HashSet<string>(KnownNames);
        known.UnionWith(method.ParameterList.Parameters.Select(p => p.Identifier.ValueText));
        known.UnionWith(method.TypeParameterList?.Parameters.Select(p => p.Identifier.ValueText) ?? []);
        known.UnionWith(body.DescendantNodes().OfType<VariableDeclaratorSyntax>().Select(v => v.Identifier.ValueText));
        return body.DescendantTokens().Where(t => t.IsKind(SyntaxKind.IdentifierToken)).All(t => known.Contains(t.ValueText));
    }
}
