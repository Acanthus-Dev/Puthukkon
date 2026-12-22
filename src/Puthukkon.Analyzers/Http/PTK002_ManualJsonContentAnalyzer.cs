using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Analyzers.Json;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.Analyzers.Http;

/// <summary>PTK002: serialize + <c>StringContent</c> → <c>PostAsJsonAsync</c> and friends.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK002_ManualJsonContentAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK002)
{
    private const string Extensions = "System.Net.Http.Json.HttpClientJsonExtensions";

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("System.Net.Http.StringContent"))
            return;

        var isAvailable = capabilities.HasType(Extensions);
        var hasDefaultOptions = capabilities.HasMember("System.Text.Json.JsonSerializerOptions", "Default");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var (model, ct) = (c.SemanticModel, c.CancellationToken);
                if (HttpJsonWrite.TryMatch((InvocationExpressionSyntax)c.Node, model, ct) is not { } match
                    || isAvailable && !capabilities.HasMember(Extensions, match.Replacement))
                {
                    return;
                }

                var aggressive = PuthukkonOptions.For(c.Options, match.Send.SyntaxTree).IsAggressive;
                // Without options the extension method writes camelCase names; the original code did not.
                var needsDefault = match.Json.Options is null && !aggressive;
                var suffix = !isAvailable
                    ? Suffix.AddPackage("System.Net.Http.Json")
                    : JsonFixability.Blocker(match.Json, aggressive, model, ct);
                if (suffix.Length == 0 && needsDefault && !hasDefaultOptions)
                    suffix = Suffix.NoFix("property names would change to camelCase");

                c.ReportDiagnostic(Finding(
                    match.Send.GetLocation(),
                    suffix.Length > 0 ? null : needsDefault ? "DefaultOptions" : "Plain",
                    [match.Replacement, suffix],
                    isAvailable ? null : DiagnosticSeverity.Info));
            },
            SyntaxKind.InvocationExpression);
    }
}
