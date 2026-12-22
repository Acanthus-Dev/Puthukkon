using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Json;

/// <summary>PTK051: JObject.Parse with fixed property names → typed model.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK051_KnownJsonShapeAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK051)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Newtonsoft.Json.Linq.JObject") is not { } json)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "Parse" || !call.TargetMethod.ContainingType.Is(json) || call.Consumer() is not IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Symbol: var local } })
                    return;

                var uses = call.Outermost().Descendants().OfType<ILocalReferenceOperation>().Where(r => local.Is(r.Local)).ToList();
                var names = uses.Select(u => u.Parent is IConversionOperation conversion ? conversion.Parent : u.Parent).OfType<IPropertyReferenceOperation>()
                    .Where(p => p.Property.IsIndexer && p.Arguments.Length == 1 && p.Arguments[0].Value.Unwrapped().ConstantValue.Value is string && p.Parent is not IAssignmentOperation)
                    .Select(p => p.Arguments[0].Value.Unwrapped().ConstantValue.Value).ToList();
                if (names.Count == uses.Count && names.Distinct().Count() is >= 2 and var count)
                    c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [count]));
            },
            OperationKind.Invocation);
    }
}
