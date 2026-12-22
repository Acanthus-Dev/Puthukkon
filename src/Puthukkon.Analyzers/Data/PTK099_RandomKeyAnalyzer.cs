using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK099: Guid.NewGuid() for database keys → Guid.CreateVersion7().</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK099_RandomKeyAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK099)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Guid", "CreateVersion7") || EntityFramework.TryCreate(capabilities) is null)
            return;

        var guid = capabilities.GetType("System.Guid");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "NewGuid" || !call.TargetMethod.ContainingType.Is(guid))
                    return;

                var property = call.Consumer() switch
                {
                    ISimpleAssignmentOperation { Target: IPropertyReferenceOperation target } => target.Property,
                    IPropertyInitializerOperation { InitializedProperties: { Length: 1 } initialized } => initialized[0],
                    _ => null,
                };
                if (property is not null && (property.Name == "Id" || property.Name == property.ContainingType.Name + "Id" || property.HasAttribute("System.ComponentModel.DataAnnotations", "KeyAttribute")))
                    c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), null, [$"{property.ContainingType.Name}.{property.Name}"]));
            },
            OperationKind.Invocation);
    }
}
