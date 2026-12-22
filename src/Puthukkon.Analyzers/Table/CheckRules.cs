using System.Collections.Immutable;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Analyzers.Http;

namespace Puthukkon.Analyzers.Table;

/// <summary>
/// Tier 2 rules: one starting point and a chain of shared checks. Each rule here has
/// <c>"implementation": "checks"</c> in <c>rules.json</c>. See <c>docs/11-rule-table.md</c>.
/// </summary>
public static class CheckRules
{
    /// <summary>All Tier 2 rules.</summary>
    public static readonly ImmutableArray<TableRule> All = ImmutableArray.Create<TableRule>(
        // PTK009: changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage.
        Rule.On<IPropertyReferenceOperation>(Descriptors.PTK009, OperationKind.PropertyReference)
            .Requires(HttpApi.HttpClient)
            .Where(Property.Named("DefaultRequestHeaders"))
            .Where(When.Mutated(HttpApi.HeaderMutators))
            .Where(When.InOrdinaryMethod)
            .Where(SameInstance.AlsoCalls(HttpApi.Sends)));
}
