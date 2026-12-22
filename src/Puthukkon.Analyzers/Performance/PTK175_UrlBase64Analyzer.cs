using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK175: Hand-made URL-safe Base64 → Base64Url.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK175_UrlBase64Analyzer() : PuthukkonAnalyzer(Descriptors.PTK175)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Buffers.Text.Base64Url", "EncodeToString"))
            return;

        var convert = capabilities.GetType("System.Convert");
        context.RegisterOperationAction(
            c =>
            {
                var steps = new HashSet<string>(StringComparer.Ordinal);
                var current = (IInvocationOperation)c.Operation;
                // Start at the outermost step only.
                if (Step(current) is null || current.Parent is IInvocationOperation outer && Step(outer) is not null)
                    return;

                while (Step(current) is { } step && steps.Add(step) && current.Instance is IInvocationOperation inner)
                    current = inner;
                if (steps.Count == 3 && current.TargetMethod is { Name: "ToBase64String", Parameters.Length: 1 } && current.TargetMethod.ContainingType.Is(convert)
                    && current.Arguments[0].Value.Type is IArrayTypeSymbol && current.Syntax is InvocationExpressionSyntax)
                {
                    c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), "Encode", []));
                }
            },
            OperationKind.Invocation);
    }

    private static string? Step(IInvocationOperation call)
    {
        if (call.TargetMethod.ContainingType.SpecialType != SpecialType.System_String)
            return null;

        var values = call.Arguments.Select(a => a.Value is IArrayCreationOperation { Initializer.ElementValues: { Length: 1 } single } ? single[0] : a.Value).Select(v => v.ConstantValue.Value?.ToString()).ToList();
        return (call.TargetMethod.Name, values.Count, values.FirstOrDefault(), values.Skip(1).FirstOrDefault()) switch
        {
            ("TrimEnd", 1, "=", _) => "=",
            ("Replace", 2, "=", "") => "=",
            ("Replace", 2, "+", "-") => "+",
            ("Replace", 2, "/", "_") => "/",
            _ => null,
        };
    }
}
