using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Mvvm;

/// <summary>A command property that <c>[RelayCommand]</c> can generate from a method (PTK041).</summary>
/// <param name="Property">The hand-written property.</param>
/// <param name="Method">The method the command runs.</param>
/// <param name="CanExecute">Name of the method or property behind <c>CanExecute</c>, or null.</param>
/// <param name="Removed">Backing field or constructor assignment that goes away with the property.</param>
/// <param name="IsCustomCommand">True when the command class is not the toolkit's.</param>
/// <param name="IsUsedInClass">True when other code of the class touches the property or its field.</param>
public sealed record RelayCommandCandidate(
    PropertyDeclarationSyntax Property,
    MethodDeclarationSyntax Method,
    string? CanExecute,
    SyntaxNode? Removed,
    bool IsCustomCommand,
    bool IsUsedInClass)
{
    /// <summary>Matches the property, or returns null.</summary>
    public static RelayCommandCandidate? TryMatch(PropertyDeclarationSyntax property, SemanticModel model, CancellationToken ct)
    {
        if (property.Parent is not ClassDeclarationSyntax type || property.ContainsDirectives || property.AttributeLists.Count > 0
            || property.Modifiers.Count != 1 || !property.Modifiers[0].IsKind(SyntaxKind.PublicKeyword)
            || !property.Identifier.ValueText.EndsWith("Command", System.StringComparison.Ordinal)
            || model.GetDeclaredSymbol(property, ct) is not { } symbol || !IsReplaceableType(symbol.Type) || ImplementsInterface(symbol))
        {
            return null;
        }

        if (FindCreation(property, type, symbol, model, ct) is not { } found
            || model.GetTypeInfo(found.Creation, ct).Type is not INamedTypeSymbol commandType
            || found.Creation is not { Initializer: null, ArgumentList.Arguments: { Count: 1 or 2 } arguments }
            || arguments.Any(a => a.NameColon is not null))
        {
            return null;
        }

        var isToolkit = commandType.IsInNamespace(MvvmToolkit.Input);
        if (!isToolkit && !commandType.AllInterfaces.Any(i => i.IsNamed("System.Windows.Input", "ICommand")))
            return null;

        if (Target(arguments[0].Expression, model, ct) is not IMethodSymbol { IsStatic: false, IsGenericMethod: false, MethodKind: MethodKind.Ordinary } method
            || !method.ContainingType.Is(symbol.ContainingType)
            || method.DeclaringSyntaxReferences.Length != 1 || method.DeclaringSyntaxReferences[0].GetSyntax(ct) is not MethodDeclarationSyntax methodSyntax
            || methodSyntax.Parent != type
            || symbol.ContainingType.GetMembers(method.Name).Length != 1
            || method.GetAttributes().Any(a => a.AttributeClass?.Name == "RelayCommandAttribute")
            || !HasMatchingSignature(method, commandType, isToolkit)
            || GeneratedName(method) != symbol.Name)
        {
            return null;
        }

        string? canExecute = null;
        if (arguments.Count == 2)
        {
            if (Target(arguments[1].Expression, model, ct) is not { } can || !can.ContainingType.Is(symbol.ContainingType)
                || !IsCanExecute(can, method) || symbol.ContainingType.GetMembers(can.Name).Length != 1)
            {
                return null;
            }

            canExecute = can.Name;
        }

        return new RelayCommandCandidate(property, methodSyntax, canExecute, found.Removed, !isToolkit, found.IsUsedInClass);
    }

    /// <summary>The property name the toolkit derives from a method.</summary>
    public static string GeneratedName(IMethodSymbol method)
    {
        var name = method.Name;
        if (name.StartsWith("On", System.StringComparison.Ordinal) && name.Length > 2 && !char.IsLower(name[2]))
            name = name.Substring(2);
        if (name.EndsWith("Async", System.StringComparison.Ordinal) && !method.ReturnsVoid)
            name = name.Substring(0, name.Length - 5);
        return name + "Command";
    }

    private static bool IsReplaceableType(ITypeSymbol type) =>
        type.IsNamed("System.Windows.Input", "ICommand") || type.IsInNamespace(MvvmToolkit.Input);

    private static bool ImplementsInterface(IPropertySymbol property) =>
        property.ContainingType.AllInterfaces.SelectMany(i => i.GetMembers(property.Name))
            .Any(m => property.Is(property.ContainingType.FindImplementationForInterfaceMember(m)));

    private static (BaseObjectCreationExpressionSyntax Creation, SyntaxNode? Removed, bool IsUsedInClass)? FindCreation(
        PropertyDeclarationSyntax property, ClassDeclarationSyntax type, IPropertySymbol symbol, SemanticModel model, CancellationToken ct)
    {
        var outsideUses = SyntaxQueries.References(type, symbol, model, ct).ToList();

        // public ICommand SaveCommand { get; }  +  SaveCommand = new RelayCommand(Save);  in the constructor
        if (property.AccessorList?.Accessors is { } accessors && accessors.All(a => a.Body is null && a.ExpressionBody is null))
        {
            if (property.Initializer is not null || accessors.Any(a => !a.IsKind(SyntaxKind.GetAccessorDeclaration) && !a.Modifiers.Any(SyntaxKind.PrivateKeyword)))
                return null;

            var assignments = outsideUses.Select(Assignment).Where(a => a is not null).ToList();
            if (assignments.Count != 1
                || assignments[0] is not { Right: BaseObjectCreationExpressionSyntax assigned, Parent: ExpressionStatementSyntax { Parent: BlockSyntax { Parent: ConstructorDeclarationSyntax } } statement })
            {
                return null;
            }

            return (assigned, statement, outsideUses.Count > 1);
        }

        var getter = property.ExpressionBody?.Expression
            ?? property.AccessorList?.Accessors switch
            {
                { Count: 1 } single when single[0].ExpressionBody is { } arrow => arrow.Expression,
                { Count: 1 } single when single[0].Body is { Statements: { Count: 1 } s } => (s[0] as ReturnStatementSyntax)?.Expression,
                _ => null,
            };

        // _saveCommand ??= new RelayCommand(Save)   |   _saveCommand ?? (_saveCommand = new RelayCommand(Save))
        var (fieldName, creation) = getter switch
        {
            AssignmentExpressionSyntax a when a.IsKind(SyntaxKind.CoalesceAssignmentExpression) => (a.Left, a.Right),
            BinaryExpressionSyntax b when b.IsKind(SyntaxKind.CoalesceExpression)
                && SyntaxQueries.Unwrap(b.Right) is AssignmentExpressionSyntax inner
                && inner.IsKind(SyntaxKind.SimpleAssignmentExpression) && inner.Left.ToString() == b.Left.ToString() => (inner.Left, inner.Right),
            _ => default,
        };
        if (fieldName is null || SyntaxQueries.Unwrap(creation) is not BaseObjectCreationExpressionSyntax lazily
            || model.GetSymbolInfo(fieldName, ct).Symbol is not IFieldSymbol { IsStatic: false, DeclaredAccessibility: Accessibility.Private } field
            || field.DeclaringSyntaxReferences[0].GetSyntax(ct).Parent?.Parent is not FieldDeclarationSyntax { Declaration.Variables: { Count: 1 } variables } declaration
            || variables[0].Initializer is not null and not { Value.RawKind: (int)SyntaxKind.NullLiteralExpression })
        {
            return null;
        }

        var fieldUses = SyntaxQueries.References(type, field, model, ct).Any(r => !property.Span.Contains(r.Span));
        return fieldUses ? null : (lazily, declaration, outsideUses.Count > 0);
    }

    private static AssignmentExpressionSyntax? Assignment(IdentifierNameSyntax reference)
    {
        ExpressionSyntax target = reference.Parent is MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } access ? access : reference;
        return target.Parent is AssignmentExpressionSyntax a && a.Left == target ? a : null;
    }

    // Save   this.Save   () => Save()   _ => Save()   () => CanSave
    private static ISymbol? Target(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        expression = SyntaxQueries.Unwrap(expression);
        if (expression is LambdaExpressionSyntax { ExpressionBody: { } body } lambda && !lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
        {
            expression = SyntaxQueries.Unwrap(body);
            if (expression is InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } call)
                expression = call.Expression;
            else if (expression is InvocationExpressionSyntax || model.GetSymbolInfo(expression, ct).Symbol is not IPropertySymbol)
                return null;
        }

        if (expression is not (IdentifierNameSyntax or MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax }))
            return null;
        var info = model.GetSymbolInfo(expression, ct);
        return info.Symbol ?? (info.CandidateSymbols.Length == 1 ? info.CandidateSymbols[0] : null);
    }

    private static bool HasMatchingSignature(IMethodSymbol method, INamedTypeSymbol commandType, bool isToolkit)
    {
        if (method.Parameters.Length > 1 || method.Parameters.Any(p => p.RefKind != RefKind.None))
            return false;

        var isAsync = commandType.Name == "AsyncRelayCommand";
        if (isAsync ? !method.ReturnType.IsNamed("System.Threading.Tasks", "Task") : !method.ReturnsVoid)
            return false;
        if (method.Parameters.IsEmpty)
            return true;

        var parameter = method.Parameters[0].Type;
        if (isAsync && parameter.IsNamed("System.Threading", "CancellationToken"))
            return true;
        // The generated command is RelayCommand<T>: T must be what the old command accepted.
        return commandType.TypeArguments.Length == 1
            ? commandType.TypeArguments[0].Is(parameter)
            : !isToolkit && parameter.SpecialType == SpecialType.System_Object;
    }

    private static bool IsCanExecute(ISymbol symbol, IMethodSymbol execute) => symbol switch
    {
        IPropertySymbol p => p.Type.SpecialType == SpecialType.System_Boolean,
        IMethodSymbol m => m.ReturnType.SpecialType == SpecialType.System_Boolean
            && (m.Parameters.IsEmpty || m.Parameters.Length == 1 && execute.Parameters.Length == 1 && m.Parameters[0].Type.Is(execute.Parameters[0].Type)),
        _ => false,
    };
}
