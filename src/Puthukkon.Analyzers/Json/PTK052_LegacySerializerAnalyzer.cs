using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Json;

/// <summary>PTK052: JavaScriptSerializer / DataContractJsonSerializer → System.Text.Json.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK052_LegacySerializerAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK052)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var script = capabilities.GetType("System.Web.Script.Serialization.JavaScriptSerializer");
        var contract = capabilities.GetType("System.Runtime.Serialization.Json.DataContractJsonSerializer");
        if (script is null && contract is null)
            return;

        var hasJson = capabilities.HasType("System.Text.Json.JsonSerializer");
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!creation.Type.Is(script) && !creation.Type.Is(contract))
                    return;

                var isDirect = creation.Type.Is(script) && creation.Arguments.IsEmpty && creation.Initializer is null
                    && creation.Syntax.Parent is MemberAccessExpressionSyntax && creation.Parent is IInvocationOperation { TargetMethod: { Name: "Serialize" or "Deserialize", Parameters.Length: 1 } };
                var canFix = isDirect && hasJson && PuthukkonOptions.For(c.Options, creation.Syntax.SyntaxTree).IsAggressive;
                var suffix = !hasJson ? Suffix.AddPackage("System.Text.Json") : canFix || !isDirect ? Suffix.None : Suffix.BehaviourNote;
                c.ReportDiagnostic(Finding(CreationLocation(creation.Syntax), canFix ? "Static" : null, [creation.Type!.Name, suffix]));
            },
            OperationKind.ObjectCreation);
    }
}
