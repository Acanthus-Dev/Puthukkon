using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Puthukkon.Core;

/// <summary>Turns an interpolated or concatenated string into a message template plus its arguments (PTK071).</summary>
public sealed class LogMessageTemplate
{
    private readonly StringBuilder _text = new();
    private readonly List<ExpressionSyntax> _arguments = [];
    private readonly HashSet<string> _names = new(StringComparer.OrdinalIgnoreCase);

    private LogMessageTemplate()
    {
    }

    /// <summary>The template text, with <c>{Name}</c> placeholders.</summary>
    public string Text => _text.ToString();

    /// <summary>One expression per placeholder.</summary>
    public IReadOnlyList<ExpressionSyntax> Arguments => _arguments;

    /// <summary>Builds the template, or returns null when a value cannot be passed as <c>object</c>.</summary>
    public static LogMessageTemplate? TryCreate(ExpressionSyntax message, SemanticModel model, CancellationToken ct)
    {
        var template = new LogMessageTemplate();
        return template.Append(message, model, ct) ? template : null;
    }

    /// <summary>PascalCase placeholder name for an expression: <c>ms</c> → <c>Ms</c>, <c>port.Id</c> → <c>PortId</c>.</summary>
    public static string NameFor(ExpressionSyntax expression)
    {
        switch (SyntaxQueries.Unwrap(expression))
        {
            case IdentifierNameSyntax id:
                return Pascal(id.Identifier.ValueText);
            case MemberAccessExpressionSyntax { Expression: ThisExpressionSyntax } m:
                return Pascal(m.Name.Identifier.ValueText);
            case MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Length" or "Count" or "Id" or "Name" or "Value" or "Key" or "Message" or "Code" or "Type" or "Status" } m:
                var owner = NameFor(m.Expression);
                return owner == "Value" ? Pascal(m.Name.Identifier.ValueText) : owner + Pascal(m.Name.Identifier.ValueText);
            case MemberAccessExpressionSyntax m:
                return Pascal(m.Name.Identifier.ValueText);
            case InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ToString" } m }:
                return NameFor(m.Expression);
            case InvocationExpressionSyntax i:
                return NameFor(i.Expression);
            case ConditionalAccessExpressionSyntax { WhenNotNull: MemberBindingExpressionSyntax b } c:
                return NameFor(c.Expression) + Pascal(b.Name.Identifier.ValueText);
            case AwaitExpressionSyntax a:
                return NameFor(a.Expression);
            default:
                return "Value";
        }
    }

    private bool Append(ExpressionSyntax expression, SemanticModel model, CancellationToken ct)
    {
        expression = SyntaxQueries.Unwrap(expression);
        switch (expression)
        {
            case InterpolatedStringExpressionSyntax interpolated:
                foreach (var content in interpolated.Contents)
                {
                    if (content is InterpolatedStringTextSyntax text)
                        AppendText(Unescape(text.TextToken.ValueText));
                    else if (content is InterpolationSyntax hole && !AppendArgument(hole.Expression, hole.AlignmentClause, hole.FormatClause, model, ct))
                        return false;
                }

                return true;
            case LiteralExpressionSyntax literal when literal.IsKind(SyntaxKind.StringLiteralExpression):
                AppendText(literal.Token.ValueText);
                return true;
            case BinaryExpressionSyntax add when add.IsKind(SyntaxKind.AddExpression)
                && model.GetTypeInfo(add, ct).Type?.SpecialType == SpecialType.System_String:
                return Append(add.Left, model, ct) && Append(add.Right, model, ct);
            default:
                return AppendArgument(expression, null, null, model, ct);
        }
    }

    private bool AppendArgument(ExpressionSyntax value, InterpolationAlignmentClauseSyntax? alignment, InterpolationFormatClauseSyntax? format, SemanticModel model, CancellationToken ct)
    {
        value = SyntaxQueries.Unwrap(value);
        var type = model.GetTypeInfo(value, ct).Type;
        if (type is null || type.IsRefLikeType || type.TypeKind == TypeKind.Pointer)
            return false;
        // A template only understands constant alignment.
        if (alignment is not null && model.GetConstantValue(alignment.Value, ct) is not { HasValue: true, Value: int })
            return false;

        var name = NameFor(value);
        var unique = name;
        for (var i = 2; !_names.Add(unique); i++)
            unique = name + i;

        _text.Append('{').Append(unique);
        if (alignment is not null)
            _text.Append(',').Append(model.GetConstantValue(alignment.Value, ct).Value);
        if (format is not null)
            _text.Append(':').Append(format.FormatStringToken.ValueText);
        _text.Append('}');
        _arguments.Add(value.WithoutTrivia());
        return true;
    }

    // Depending on the compiler version, ValueText of interpolated text keeps the doubled braces.
    private static string Unescape(string text) => text.Replace("{{", "{").Replace("}}", "}");

    private void AppendText(string text) => _text.Append(text.Replace("{", "{{").Replace("}", "}}"));

    private static string Pascal(string name)
    {
        name = name.TrimStart('_', '@');
        return name.Length == 0 ? "Value" : char.ToUpperInvariant(name[0]) + name.Substring(1);
    }
}
