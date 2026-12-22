using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK035: Properties.Settings.Default → options / user settings service.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK035_SettingsDefaultAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK035)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("System.Configuration.ApplicationSettingsBase") is not { } settings)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var member = ((IPropertyReferenceOperation)c.Operation).Property;
                if (member is not { Name: "Default", IsStatic: true } || !member.ContainingType.IsOrInherits(settings))
                    return;

                var name = c.Operation.Parent is IPropertyReferenceOperation value ? $"{member.ContainingType.Name}.{value.Property.Name}" : member.ContainingType.Name;
                c.ReportDiagnostic(Finding(c.Operation.Syntax.GetLocation(), null, [name]));
            },
            OperationKind.PropertyReference);
    }
}
