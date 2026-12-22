using System.Collections.Immutable;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK157: Load, change and save loops → ExecuteUpdate / ExecuteDelete.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK157_BulkChangeAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK157)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var hasBulk = capabilities.HasMember("Microsoft.EntityFrameworkCore.RelationalQueryableExtensions", "ExecuteUpdate")
            || capabilities.HasMember("Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions", "ExecuteUpdate");
        if (!hasBulk || EntityFramework.TryCreate(capabilities) is not { } entityFramework)
            return;

        context.RegisterOperationAction(
            c =>
            {
                if (c.Operation is not IForEachLoopOperation { Syntax: ForEachStatementSyntax syntax } loop || loop.Locals.Length != 1)
                    return;

                var statements = loop.Body is IBlockOperation block ? block.Operations : ImmutableArray.Create(loop.Body);
                var kinds = statements.Select(s => Change(s, loop.Locals[0])).Distinct().ToList();
                if (kinds.Count != 1 || kinds[0] is not { } replacement)
                    return;

                var root = loop.Outermost();
                var source = loop.Collection.Unwrapped();
                if (source is ILocalReferenceOperation local)
                    source = root.Descendants().OfType<IVariableDeclaratorOperation>().FirstOrDefault(d => local.Local.Is(d.Symbol))?.GetVariableInitializer()?.Value;
                if (entityFramework.CallsOnDbSet(source) is null
                    || !root.Descendants().OfType<IInvocationOperation>().Any(i => i.TargetMethod.Name is "SaveChanges" or "SaveChangesAsync"))
                {
                    return;
                }

                c.ReportDiagnostic(Finding(syntax.ForEachKeyword.GetLocation(), null, [replacement]));
            },
            OperationKind.Loop);
    }

    private static string? Change(IOperation statement, ILocalSymbol row) => statement is IExpressionStatementOperation { Operation: var operation }
        ? operation switch
        {
            ISimpleAssignmentOperation { Target: IPropertyReferenceOperation property } assignment when row.Is(property.Instance.ReferencedSymbol())
                && !assignment.Value.DescendantsAndSelf().Any(o => o is IInvocationOperation or IAwaitOperation) => "ExecuteUpdate",
            IInvocationOperation { TargetMethod.Name: "Remove", Arguments: { Length: 1 } arguments } when row.Is(arguments[0].Value.ReferencedSymbol()) => "ExecuteDelete",
            _ => null,
        }
        : null;
}
