using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.Analyzers.Json;

/// <summary>PTK050: <c>JsonConvert</c> → <c>System.Text.Json.JsonSerializer</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK050_NewtonsoftJsonConvertAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK050)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasType("Newtonsoft.Json.JsonConvert"))
            return;

        var isAvailable = capabilities.HasType("System.Text.Json.JsonSerializer");
        var hasWebOptions = capabilities.HasMember("System.Text.Json.JsonSerializerOptions", "Web");
        var hasWebDefaults = capabilities.HasType("System.Text.Json.JsonSerializerDefaults");
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var (model, ct) = (c.SemanticModel, c.CancellationToken);
                if (JsonCall.TryMatch((InvocationExpressionSyntax)c.Node, model, ct) is not { IsNewtonsoft: true } call)
                    return;

                var options = PuthukkonOptions.For(c.Options, call.Syntax.SyntaxTree);
                if (options.JsonTarget == JsonTarget.KeepNewtonsoft)
                    return;

                string suffix;
                if (!isAvailable)
                    suffix = Suffix.AddPackage("System.Text.Json");
                else if (options.JsonTarget != JsonTarget.SystemTextJson)
                    suffix = " (set puthukkon.json.target = system_text_json to enable the fix)";
                else if (UsesJTokens(call.Syntax))
                    suffix = Suffix.NoFix("the file also uses JObject or JToken");
                else
                    suffix = JsonFixability.Blocker(call, options.IsAggressive, model, ct);

                var fix = call.IsSerialize ? "Serialize" : hasWebOptions ? "DeserializeWeb" : hasWebDefaults ? "DeserializeDefaults" : null;
                c.ReportDiagnostic(Finding(
                    call.Syntax.GetLocation(),
                    suffix.Length == 0 ? fix : null,
                    [call.IsSerialize ? "JsonSerializer.Serialize" : "JsonSerializer.Deserialize", suffix]));
            },
            SyntaxKind.InvocationExpression);
    }

    private static bool UsesJTokens(SyntaxNode node) =>
        node.SyntaxTree.GetRoot().DescendantNodes().OfType<UsingDirectiveSyntax>().Any(u => u.Name?.ToString() == "Newtonsoft.Json.Linq");
}
