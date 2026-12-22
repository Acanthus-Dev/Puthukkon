using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core.Json;

/// <summary>A call to <c>JsonConvert</c> or <c>JsonSerializer</c> that converts between a model and a string.</summary>
public sealed record JsonCall(
    InvocationExpressionSyntax Syntax,
    bool IsNewtonsoft,
    bool IsSerialize,
    ITypeSymbol ModelType,
    ExpressionSyntax Input,
    ExpressionSyntax? Options,
    bool HasUnsupportedArguments)
{
    /// <summary>Explicit type arguments of the call, e.g. <c>&lt;Port&gt;</c>, or null.</summary>
    public TypeArgumentListSyntax? TypeArguments =>
        ((Syntax.Expression as MemberAccessExpressionSyntax)?.Name ?? Syntax.Expression as SimpleNameSyntax) is GenericNameSyntax generic
            ? generic.TypeArgumentList
            : null;

    /// <summary>Matches the call, or returns null.</summary>
    public static JsonCall? TryMatch(InvocationExpressionSyntax syntax, SemanticModel model, CancellationToken ct)
    {
        var name = (syntax.Expression as MemberAccessExpressionSyntax)?.Name.Identifier.ValueText
            ?? (syntax.Expression as SimpleNameSyntax)?.Identifier.ValueText;
        if (name is not ("DeserializeObject" or "Deserialize" or "SerializeObject" or "Serialize"))
            return null;
        if (model.GetSymbolInfo(syntax, ct).Symbol is not IMethodSymbol { IsStatic: true } method || syntax.ArgumentList.Arguments.Count == 0)
            return null;

        var isNewtonsoft = method.ContainingType.IsNamed("Newtonsoft.Json", "JsonConvert");
        if (!isNewtonsoft && !method.ContainingType.IsNamed("System.Text.Json", "JsonSerializer"))
            return null;

        var isSerialize = name.StartsWith("Serialize", System.StringComparison.Ordinal);
        var arguments = syntax.ArgumentList.Arguments;
        var input = arguments[0];
        if (input.NameColon is not null)
            return null;

        ITypeSymbol? modelType;
        if (isSerialize)
        {
            // Serialize(value) returning string; not the Stream/Utf8JsonWriter overloads.
            if (method.ReturnType.SpecialType != SpecialType.System_String)
                return null;
            modelType = method.TypeArguments.Length == 1 ? method.TypeArguments[0] : model.GetTypeInfo(input.Expression, ct).Type;
        }
        else
        {
            if (method.TypeArguments.Length != 1 || method.Parameters[0].Type.SpecialType != SpecialType.System_String)
                return null;
            modelType = method.TypeArguments[0];
        }

        if (modelType is null)
            return null;

        ExpressionSyntax? options = null;
        var unsupported = false;
        if (arguments.Count > 1)
        {
            if (arguments.Count == 2 && !isNewtonsoft && method.Parameters.Last().Type.IsNamed("System.Text.Json", "JsonSerializerOptions"))
                options = arguments[1].Expression;
            else
                unsupported = true;
        }

        return new JsonCall(syntax, isNewtonsoft, isSerialize, modelType, input.Expression, options, unsupported);
    }

    /// <summary>True when the call sits in a <c>try</c> that catches a Newtonsoft exception type.</summary>
    public bool IsGuardedByNewtonsoftCatch(SemanticModel model, CancellationToken ct) =>
        IsNewtonsoft && Syntax.Ancestors().OfType<TryStatementSyntax>()
            .SelectMany(t => t.Catches)
            .Any(c => c.Declaration is { } d && model.GetTypeInfo(d.Type, ct).Type.IsInNamespace("Newtonsoft.Json"));
}
