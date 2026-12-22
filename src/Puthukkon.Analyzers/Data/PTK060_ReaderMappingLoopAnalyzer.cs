using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK060: hand-written ADO.NET mapping loop → Dapper / EF Core.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK060_ReaderMappingLoopAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK060)
{
    private const int MinimumColumns = 2;

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var dataReader = capabilities.GetType("System.Data.IDataReader");
        var dataRecord = capabilities.GetType("System.Data.IDataRecord");
        if (dataReader is null || dataRecord is null)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var loop = (IWhileLoopOperation)c.Operation;
                if (loop.Syntax is not WhileStatementSyntax syntax || !IsRead(loop.Condition, dataReader))
                    return;

                // The mapped type: the first object created in the loop that is not an exception or a DB helper.
                var created = loop.Body.Descendants().OfType<IObjectCreationOperation>()
                    .Select(o => o.Type).FirstOrDefault(t => t is not null && !t.IsInNamespace("System"));
                var columns = loop.Body.Descendants().Count(o => IsColumnRead(o, dataRecord));
                if (created is null || columns < MinimumColumns)
                    return;

                var span = Microsoft.CodeAnalysis.Text.TextSpan.FromBounds(syntax.WhileKeyword.SpanStart, syntax.CloseParenToken.Span.End);
                c.ReportDiagnostic(Finding(Location.Create(syntax.SyntaxTree, span), null, [created.Name]));
            },
            OperationKind.Loop);
    }

    private static bool IsRead(IOperation? condition, INamedTypeSymbol dataReader)
    {
        if (condition is IAwaitOperation awaited)
            condition = awaited.Operation;
        if (condition is IInvocationOperation { TargetMethod.Name: "ConfigureAwait", Instance: { } inner })
            condition = inner;
        return condition is IInvocationOperation { TargetMethod.Name: "Read" or "ReadAsync", Instance.Type: { } type } && type.IsOrInherits(dataReader);
    }

    private static bool IsColumnRead(IOperation operation, INamedTypeSymbol dataRecord) => operation switch
    {
        IPropertyReferenceOperation { Property.IsIndexer: true, Instance.Type: { } type } => type.IsOrInherits(dataRecord),
        IInvocationOperation { TargetMethod.Name: var name, Instance.Type: { } type } =>
            name.StartsWith("Get", System.StringComparison.Ordinal) && name != "GetOrdinal" && type.IsOrInherits(dataRecord),
        _ => false,
    };
}
