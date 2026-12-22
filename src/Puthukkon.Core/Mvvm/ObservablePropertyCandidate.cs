using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Mvvm;

/// <summary>A property with backing field and change notification that the toolkit can generate (PTK040).</summary>
public sealed class ObservablePropertyCandidate
{
    private readonly List<string> _alsoNotify = [];
    private readonly List<string> _commands = [];

    private ObservablePropertyCandidate(PropertyDeclarationSyntax property, FieldDeclarationSyntax field, IFieldSymbol fieldSymbol)
    {
        Property = property;
        Field = field;
        FieldSymbol = fieldSymbol;
    }

    public PropertyDeclarationSyntax Property { get; }

    public FieldDeclarationSyntax Field { get; }

    public IFieldSymbol FieldSymbol { get; }

    /// <summary>Other properties the setter raises.</summary>
    public IReadOnlyList<string> AlsoNotify => _alsoNotify;

    /// <summary>Commands whose <c>CanExecute</c> the setter re-queries.</summary>
    public IReadOnlyList<string> Commands => _commands;

    /// <summary>True when the setter skips unchanged values exactly like the generated property does.</summary>
    public bool ComparesLikeGenerated { get; private set; }

    /// <summary>True when the signature can be reproduced by the generator.</summary>
    public bool HasGeneratedShape { get; private set; }

    /// <summary>Matches the property, or returns null.</summary>
    public static ObservablePropertyCandidate? TryMatch(PropertyDeclarationSyntax property, SemanticModel model, CancellationToken ct)
    {
        if (property.AccessorList?.Accessors is not { Count: 2 } accessors || property.Parent is not ClassDeclarationSyntax type
            || property.ContainsDirectives || property.ExplicitInterfaceSpecifier is not null)
        {
            return null;
        }

        var getter = accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.GetAccessorDeclaration));
        var setter = accessors.FirstOrDefault(a => a.IsKind(SyntaxKind.SetAccessorDeclaration));
        if (getter is null || setter is null || ReturnedField(getter, model, ct) is not { } field
            || field.IsStatic || field.IsReadOnly || field.DeclaredAccessibility != Accessibility.Private
            || field.DeclaringSyntaxReferences.Length != 1
            || field.DeclaringSyntaxReferences[0].GetSyntax(ct).Parent?.Parent is not FieldDeclarationSyntax { Declaration.Variables.Count: 1 } fieldSyntax
            || fieldSyntax.Parent != type || fieldSyntax.ContainsDirectives
            || model.GetDeclaredSymbol(property, ct) is not { } symbol || !field.Type.Is(symbol.Type))
        {
            return null;
        }

        var candidate = new ObservablePropertyCandidate(property, fieldSyntax, field);
        if (!candidate.MatchSetter(setter, model, ct))
            return null;

        candidate.HasGeneratedShape =
            property.Modifiers.Count == 1 && property.Modifiers[0].IsKind(SyntaxKind.PublicKeyword)
            && accessors.All(a => a.Modifiers.Count == 0 && a.AttributeLists.Count == 0)
            && GeneratedName(field.Name) == property.Identifier.ValueText
            && field.Name != property.Identifier.ValueText
            && !field.IsVolatile;
        return candidate;
    }

    /// <summary>The property name the toolkit derives from a field name.</summary>
    public static string GeneratedName(string field)
    {
        var name = field.StartsWith("m_", System.StringComparison.Ordinal) ? field.Substring(2) : field.TrimStart('_');
        return name.Length == 0 ? "" : char.ToUpperInvariant(name[0]) + name.Substring(1);
    }

    private static IFieldSymbol? ReturnedField(AccessorDeclarationSyntax getter, SemanticModel model, CancellationToken ct)
    {
        var expression = getter.ExpressionBody?.Expression
            ?? (getter.Body is { Statements: { Count: 1 } statements } ? (statements[0] as ReturnStatementSyntax)?.Expression : null);
        return expression is null ? null : FieldOf(expression, model, ct);
    }

    private static IFieldSymbol? FieldOf(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) => expression switch
    {
        IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } => model.GetSymbolInfo(expression, ct).Symbol as IFieldSymbol,
        _ => null,
    };

    private bool MatchSetter(AccessorDeclarationSyntax setter, SemanticModel model, CancellationToken ct)
    {
        IReadOnlyList<StatementSyntax> statements;
        if (setter.ExpressionBody is { } arrow)
            return IsSetProperty(arrow.Expression, model, ct) && (ComparesLikeGenerated = true);
        if (setter.Body is not { } body)
            return false;

        statements = body.Statements;
        switch (statements.FirstOrDefault())
        {
            // SetProperty(ref _name, value);  [notifications]
            case ExpressionStatementSyntax first when IsSetProperty(first.Expression, model, ct):
                // Extra notifications were raised even for unchanged values.
                ComparesLikeGenerated = statements.Count == 1;
                return Notifications(statements.Skip(1), model, ct, out _);

            // if (SetProperty(ref _name, value)) { notifications }
            case IfStatementSyntax { Else: null } check when statements.Count == 1 && IsSetProperty(check.Condition, model, ct):
                ComparesLikeGenerated = true;
                return Notifications(SyntaxQueries.Statements(check.Statement), model, ct, out _);

            // if (_name != value) { _name = value; OnPropertyChanged(); }
            case IfStatementSyntax { Else: null } check when statements.Count == 1 && IsComparison(check.Condition, equal: false, model, ct):
                return Assignment(SyntaxQueries.Statements(check.Statement), model, ct);

            // if (_name == value) return;  _name = value; OnPropertyChanged();
            case IfStatementSyntax { Else: null } check when SyntaxQueries.SingleStatement(check.Statement) is ReturnStatementSyntax
                && IsComparison(check.Condition, equal: true, model, ct):
                return Assignment(statements.Skip(1).ToList(), model, ct);

            // _name = value; OnPropertyChanged();
            default:
                ComparesLikeGenerated = false;
                return Assignment(statements, model, ct);
        }
    }

    private bool Assignment(IReadOnlyList<StatementSyntax> statements, SemanticModel model, CancellationToken ct) =>
        statements.Count > 1
        && statements[0] is ExpressionStatementSyntax { Expression: AssignmentExpressionSyntax assignment }
        && assignment.IsKind(SyntaxKind.SimpleAssignmentExpression)
        && FieldSymbol.Is(FieldOf(assignment.Left, model, ct)) && IsValue(assignment.Right)
        && Notifications(statements.Skip(1), model, ct, out var raisesItself) && raisesItself;

    private bool Notifications(IEnumerable<StatementSyntax> statements, SemanticModel model, CancellationToken ct, out bool raisesItself)
    {
        raisesItself = false;
        foreach (var statement in statements)
        {
            if (statement is not ExpressionStatementSyntax { Expression: InvocationExpressionSyntax call })
                return false;

            if (RaisedProperty(call, model, ct) is { } name)
            {
                if (name == Property.Identifier.ValueText)
                    raisesItself = true;
                else if (FieldSymbol.ContainingType.GetMembers(name).OfType<IPropertySymbol>().Any())
                    _alsoNotify.Add(name);
                else
                    return false;
            }
            else if (call.Expression is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "NotifyCanExecuteChanged", Expression: IdentifierNameSyntax command }
                && model.GetSymbolInfo(command, ct).Symbol is IPropertySymbol { Type: var type }
                && (type.IsNamed(MvvmToolkit.Input, "IRelayCommand") || type.AllInterfaces.Any(i => i.IsNamed(MvvmToolkit.Input, "IRelayCommand"))))
            {
                _commands.Add(command.Identifier.ValueText);
            }
            else
            {
                return false;
            }
        }

        return true;
    }

    // OnPropertyChanged();  OnPropertyChanged(nameof(X));  OnPropertyChanged("X");
    private string? RaisedProperty(InvocationExpressionSyntax call, SemanticModel model, CancellationToken ct)
    {
        var name = (call.Expression as IdentifierNameSyntax ?? (call.Expression as MemberAccessExpressionSyntax)?.Name)?.Identifier.ValueText;
        if (name is not ("OnPropertyChanged" or "RaisePropertyChanged" or "NotifyPropertyChanged" or "RaisePropertyChangedEvent")
            || model.GetSymbolInfo(call, ct).Symbol is not IMethodSymbol { Parameters: { Length: 1 } parameters }
            || parameters[0].Type.SpecialType != SpecialType.System_String)
        {
            return null;
        }

        if (call.ArgumentList.Arguments.Count == 0)
            return parameters[0].HasAttribute("System.Runtime.CompilerServices", "CallerMemberNameAttribute") ? Property.Identifier.ValueText : null;
        return SyntaxQueries.NameArgument(call.ArgumentList.Arguments[0].Expression);
    }

    // SetProperty(ref _name, value)  with an optional name of this property
    private bool IsSetProperty(ExpressionSyntax expression, SemanticModel model, CancellationToken ct) =>
        SyntaxQueries.Unwrap(expression) is InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 2 or 3 } arguments } call
        && (call.Expression as IdentifierNameSyntax ?? (call.Expression as MemberAccessExpressionSyntax)?.Name)?.Identifier.ValueText is "SetProperty"
        && arguments[0].RefKindKeyword.IsKind(SyntaxKind.RefKeyword)
        && FieldSymbol.Is(FieldOf(arguments[0].Expression, model, ct))
        && IsValue(arguments[1].Expression)
        && (arguments.Count == 2 || SyntaxQueries.NameArgument(arguments[2].Expression) == Property.Identifier.ValueText);

    private bool IsComparison(ExpressionSyntax condition, bool equal, SemanticModel model, CancellationToken ct)
    {
        condition = SyntaxQueries.Unwrap(condition);
        if (condition is PrefixUnaryExpressionSyntax not && not.IsKind(SyntaxKind.LogicalNotExpression))
            return IsComparison(not.Operand, !equal, model, ct);

        switch (condition)
        {
            case BinaryExpressionSyntax b when b.IsKind(equal ? SyntaxKind.EqualsExpression : SyntaxKind.NotEqualsExpression):
                ComparesLikeGenerated = !OperatorDiffersFromEquals(FieldSymbol.Type);
                return IsFieldAndValue(b.Left, b.Right, model, ct);
            case InvocationExpressionSyntax { ArgumentList.Arguments: { Count: 2 } args } call when equal
                && model.GetSymbolInfo(call, ct).Symbol is IMethodSymbol { Name: "Equals" } method
                && (method.ContainingType.SpecialType == SpecialType.System_Object || method.ContainingType.Name is "EqualityComparer" or "IEqualityComparer"):
                ComparesLikeGenerated = call.Expression.ToString().Contains(".Default.") || method.ContainingType.SpecialType == SpecialType.System_Object;
                return IsFieldAndValue(args[0].Expression, args[1].Expression, model, ct);
            default:
                return false;
        }
    }

    // == compares references here, while the generated code calls an overridden Equals.
    private static bool OperatorDiffersFromEquals(ITypeSymbol type)
    {
        if (type.IsValueType || type.SpecialType == SpecialType.System_String || type is INamedTypeSymbol { IsRecord: true })
            return false;
        if (type.GetMembers("op_Equality").Any())
            return false;
        for (var current = type; current is not null && current.SpecialType != SpecialType.System_Object; current = current.BaseType)
        {
            if (current.GetMembers("Equals").OfType<IMethodSymbol>().Any(m => m.IsOverride))
                return true;
        }

        return type.TypeKind == TypeKind.TypeParameter;
    }

    private bool IsFieldAndValue(ExpressionSyntax a, ExpressionSyntax b, SemanticModel model, CancellationToken ct) =>
        FieldSymbol.Is(FieldOf(a, model, ct)) && IsValue(b) || FieldSymbol.Is(FieldOf(b, model, ct)) && IsValue(a);

    private static bool IsValue(ExpressionSyntax expression) => expression is IdentifierNameSyntax { Identifier.ValueText: "value" };
}
