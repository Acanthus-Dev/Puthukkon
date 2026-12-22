using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>An immutable data class that can be written as a positional record (PTK090).</summary>
public sealed class RecordCandidate
{
    private RecordCandidate(ClassDeclarationSyntax declaration, IReadOnlyList<PropertyDeclarationSyntax> properties, bool hasValueEquality, bool isPlain)
    {
        Declaration = declaration;
        Properties = properties;
        HasValueEquality = hasValueEquality;
        IsPlain = isPlain;
    }

    public ClassDeclarationSyntax Declaration { get; }

    /// <summary>The properties in constructor parameter order.</summary>
    public IReadOnlyList<PropertyDeclarationSyntax> Properties { get; }

    /// <summary>True when the class already compares all its properties by value.</summary>
    public bool HasValueEquality { get; }

    /// <summary>False when members carry comments or attributes that a positional record cannot keep.</summary>
    public bool IsPlain { get; }

    /// <summary>Matches the class shape, or returns null.</summary>
    public static RecordCandidate? TryMatch(ClassDeclarationSyntax type, SemanticModel model, CancellationToken ct)
    {
        if (type.Modifiers.Any(m => m.IsKind(SyntaxKind.StaticKeyword) || m.IsKind(SyntaxKind.AbstractKeyword) || m.IsKind(SyntaxKind.PartialKeyword))
            || type.ParameterList is not null || type.ContainsDirectives
            || model.GetDeclaredSymbol(type, ct) is not { } symbol
            || symbol.BaseType?.SpecialType != SpecialType.System_Object
            || symbol.Interfaces.Any(i => !(i.IsNamed("System", "IEquatable") && i.TypeArguments[0].Is(symbol))))
        {
            return null;
        }

        var properties = new List<PropertyDeclarationSyntax>();
        ConstructorDeclarationSyntax? constructor = null;
        MethodDeclarationSyntax? hash = null;
        var equals = new List<MethodDeclarationSyntax>();
        foreach (var member in type.Members)
        {
            switch (member)
            {
                case PropertyDeclarationSyntax p when IsGetOnlyAuto(p):
                    properties.Add(p);
                    break;
                case ConstructorDeclarationSyntax c when constructor is null && c.Initializer is null && c.Modifiers.Any(SyntaxKind.PublicKeyword):
                    constructor = c;
                    break;
                case MethodDeclarationSyntax { Identifier.ValueText: "Equals", ParameterList.Parameters.Count: 1 } m:
                    equals.Add(m);
                    break;
                case MethodDeclarationSyntax { Identifier.ValueText: "GetHashCode", ParameterList.Parameters.Count: 0 } m:
                    hash = m;
                    break;
                case OperatorDeclarationSyntax o when o.OperatorToken.IsKind(SyntaxKind.EqualsEqualsToken) || o.OperatorToken.IsKind(SyntaxKind.ExclamationEqualsToken):
                    break;
                default:
                    return null;
            }
        }

        if (constructor is null || properties.Count == 0 || Order(constructor, properties, model, ct) is not { } ordered)
            return null;

        var hasEquality = equals.Count > 0 && hash is not null
            && properties.All(p => equals.Any(e => Uses(e, p)) && Uses(hash, p));
        var isPlain = type.Members.All(m => m.AttributeLists.Count == 0 && !HasComments(m))
            && constructor.ParameterList.Parameters.All(p => p.AttributeLists.Count == 0 && p.Default is null && p.Modifiers.Count == 0);
        return new RecordCandidate(type, ordered, hasEquality, isPlain);
    }

    private static bool Uses(SyntaxNode node, PropertyDeclarationSyntax property) =>
        node.DescendantTokens().Any(t => t.IsKind(SyntaxKind.IdentifierToken) && t.ValueText == property.Identifier.ValueText);

    private static bool HasComments(SyntaxNode node) =>
        node.DescendantTrivia().Any(t => !t.IsKind(SyntaxKind.WhitespaceTrivia) && !t.IsKind(SyntaxKind.EndOfLineTrivia));

    private static bool IsGetOnlyAuto(PropertyDeclarationSyntax property) =>
        property is { AccessorList.Accessors: var accessors, Initializer: null, ExpressionBody: null }
        && property.Modifiers.Count == 1 && property.Modifiers[0].IsKind(SyntaxKind.PublicKeyword)
        && accessors.Any(SyntaxKind.GetAccessorDeclaration)
        && accessors.All(a => a is { Body: null, ExpressionBody: null, Modifiers.Count: 0 } && a.Kind() is SyntaxKind.GetAccessorDeclaration or SyntaxKind.InitAccessorDeclaration);

    // Every parameter is assigned to exactly one property, and the constructor does nothing else.
    private static List<PropertyDeclarationSyntax>? Order(
        ConstructorDeclarationSyntax constructor, List<PropertyDeclarationSyntax> properties, SemanticModel model, CancellationToken ct)
    {
        var parameters = constructor.ParameterList.Parameters;
        if (parameters.Count != properties.Count)
            return null;

        IReadOnlyList<ExpressionSyntax?> assignments = constructor.ExpressionBody is { } arrow
            ? [arrow.Expression]
            : constructor.Body?.Statements.Select(s => (s as ExpressionStatementSyntax)?.Expression).ToList() ?? [];
        if (assignments.Count != properties.Count)
            return null;

        var byParameter = new Dictionary<string, PropertyDeclarationSyntax>();
        foreach (var expression in assignments)
        {
            if (expression is not AssignmentExpressionSyntax { Right: IdentifierNameSyntax value } assignment || !assignment.IsKind(SyntaxKind.SimpleAssignmentExpression))
                return null;
            var target = assignment.Left switch
            {
                IdentifierNameSyntax id => id.Identifier.ValueText,
                MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } m => m.Name.Identifier.ValueText,
                _ => null,
            };
            var property = properties.FirstOrDefault(p => p.Identifier.ValueText == target);
            if (property is null || byParameter.ContainsKey(value.Identifier.ValueText))
                return null;
            byParameter.Add(value.Identifier.ValueText, property);
        }

        var ordered = new List<PropertyDeclarationSyntax>();
        foreach (var parameter in parameters)
        {
            if (!byParameter.TryGetValue(parameter.Identifier.ValueText, out var property)
                || !SymbolEqualityComparer.IncludeNullability.Equals(model.GetTypeInfo(parameter.Type!, ct).Type, model.GetTypeInfo(property.Type, ct).Type)
                || ordered.Contains(property)
                // Callers deserialize or bind by name: only the casing may change.
                || !string.Equals(parameter.Identifier.ValueText, property.Identifier.ValueText, StringComparison.OrdinalIgnoreCase))
            {
                return null;
            }

            ordered.Add(property);
        }

        return ordered;
    }
}
