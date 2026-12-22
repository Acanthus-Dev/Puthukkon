using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers.Json;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK001: read string + deserialize → <c>GetFromJsonAsync</c> / <c>ReadFromJsonAsync</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK001_ManualJsonDeserializationAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK001)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Net.Http.HttpContent"))
            return;

        var isAvailable = capabilities.HasType("System.Net.Http.Json.HttpClientJsonExtensions");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var (model, ct) = (c.SemanticModel, c.CancellationToken);
                if (JsonCall.TryMatch((InvocationExpressionSyntax)c.Node, model, ct) is not { IsSerialize: false } json
                    || HttpJsonRead.TryMatch(json, model, ct) is not { } match)
                {
                    return;
                }

                var suffix = isAvailable
                    ? JsonFixability.Blocker(json, PuthukkonOptions.For(c.Options, json.Syntax.SyntaxTree).IsAggressive, model, ct)
                    : Suffix.AddPackage("System.Net.Http.Json");
                var isGet = match.Get is not null;
                c.ReportDiagnostic(Finding(
                    json.Syntax.GetLocation(),
                    suffix.Length > 0 ? null : isGet ? "Get" : "Read",
                    [isGet ? "GetFromJsonAsync" : "ReadFromJsonAsync", suffix],
                    isAvailable ? null : DiagnosticSeverity.Info));
            },
            SyntaxKind.InvocationExpression);
    }
}
