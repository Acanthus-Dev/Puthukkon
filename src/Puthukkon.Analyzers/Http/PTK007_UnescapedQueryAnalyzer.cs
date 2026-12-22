using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK007: Query strings built by concatenation → escaped query strings.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK007_UnescapedQueryAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK007)
{
    private static readonly Regex QueryName = new(@"[?&](?<name>[^=&?\s]+)=$", RegexOptions.CultureInvariant);

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Net.Http.HttpClient") is not { } client)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (!(call.Receiver()?.Unwrapped().Type).IsOrInherits(client) || call.Arguments.ArgumentFor("requestUri") is not { } uri)
                    return;

                var parts = new List<(string? Text, IOperation? Value)>();
                Flatten(uri.Unwrapped(), parts);
                for (var i = 1; i < parts.Count; i++)
                {
                    if (parts[i].Value is { Type.SpecialType: SpecialType.System_String } value && value is not IInvocationOperation && !value.ConstantValue.HasValue
                        && parts[i - 1].Text is { } before && QueryName.Match(before) is { Success: true } match)
                    {
                        c.ReportDiagnostic(Finding(value.Syntax.GetLocation(), null, [match.Groups["name"].Value + "="]));
                    }
                }
            },
            OperationKind.Invocation);
    }

    private static void Flatten(IOperation value, List<(string? Text, IOperation? Value)> parts)
    {
        switch (value)
        {
            case { ConstantValue: { HasValue: true, Value: string text } }:
                parts.Add((text, null));
                break;
            case IBinaryOperation { OperatorKind: BinaryOperatorKind.Add } add:
                Flatten(add.LeftOperand.Unwrapped(), parts);
                Flatten(add.RightOperand.Unwrapped(), parts);
                break;
            case IInterpolatedStringOperation interpolated:
                foreach (var part in interpolated.Parts)
                {
                    if (part is IInterpolatedStringTextOperation text)
                        parts.Add((text.Text.ConstantValue.Value as string, null));
                    else if (part is IInterpolationOperation hole)
                        parts.Add((null, hole.Expression.Unwrapped()));
                }

                break;
            default:
                parts.Add((null, value));
                break;
        }
    }
}
