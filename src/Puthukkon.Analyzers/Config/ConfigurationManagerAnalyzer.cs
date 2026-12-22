using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Config;

/// <summary>Shared detection of string-keyed reads from a <c>ConfigurationManager</c> collection (PTK030, PTK031).</summary>
public abstract class ConfigurationManagerAnalyzer(DiagnosticDescriptor rule, string collection) : PuthukkonAnalyzer(rule)
{
    /// <inheritdoc />
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var managers = new List<INamedTypeSymbol>();
        foreach (var name in new[] { "System.Configuration.ConfigurationManager", "System.Web.Configuration.WebConfigurationManager" })
        {
            if (capabilities.GetType(name) is { } type)
                managers.Add(type);
        }

        if (managers.Count == 0)
            return;

        // ConfigurationManager.AppSettings["Key"]
        context.RegisterOperationAction(
            c =>
            {
                var indexer = (IPropertyReferenceOperation)c.Operation;
                if (indexer.Property.IsIndexer && indexer.Arguments.Length == 1 && IsCollection(indexer.Instance, managers))
                    Report(c, indexer.Arguments[0].Value);
            },
            OperationKind.PropertyReference);

        // ConfigurationManager.AppSettings.Get("Key")
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name == "Get" && call.Arguments.Length == 1 && IsCollection(call.Instance, managers))
                    Report(c, call.Arguments[0].Value);
            },
            OperationKind.Invocation);
    }

    private void Report(OperationAnalysisContext context, IOperation key)
    {
        var text = key.ConstantValue is { HasValue: true, Value: string constant } ? constant : null;
        context.ReportDiagnostic(Finding(
            context.Operation.Syntax.GetLocation(), null, [text ?? key.Syntax.ToString()], properties: [(DiagnosticProperties.Key, text)]));
    }

    private bool IsCollection(IOperation? instance, List<INamedTypeSymbol> managers) =>
        instance is IPropertyReferenceOperation { Property: var property } && property.Name == collection
        && managers.Any(m => m.Is(property.ContainingType));
}
