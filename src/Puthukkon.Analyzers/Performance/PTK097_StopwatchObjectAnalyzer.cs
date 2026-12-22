using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK097: Stopwatch object for one measurement → GetTimestamp / GetElapsedTime.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK097_StopwatchObjectAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK097)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (!capabilities.HasMember("System.Diagnostics.Stopwatch", "GetElapsedTime"))
            return;

        var stopwatch = capabilities.GetType("System.Diagnostics.Stopwatch");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.TargetMethod.Name != "StartNew" || !call.TargetMethod.ContainingType.Is(stopwatch)
                    || call.Syntax.Parent is not EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax } } declarator }
                    || call.SemanticModel!.GetDeclaredSymbol(declarator, c.CancellationToken) is not ILocalSymbol local)
                {
                    return;
                }

                var uses = SyntaxQueries.References(SyntaxQueries.MemberScope(declarator), local, call.SemanticModel!, c.CancellationToken).ToList();
                var stops = uses.Where(IsStop).ToList();
                var reads = uses.Where(u => u.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Elapsed" or "ElapsedMilliseconds" }).ToList();
                if (reads.Count == 0 || stops.Count + reads.Count != uses.Count)
                    return;

                var canFix = stops.Count == 0 || (stops.Count == 1 && reads.Count == 1 && FollowsDirectly(stops[0], reads[0]));
                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), canFix ? "Timestamp" : null, [canFix ? Suffix.None : Suffix.NoFix("the time is read later than it is stopped")]));
            },
            OperationKind.Invocation);
    }

    private static bool IsStop(IdentifierNameSyntax use) =>
        use.Parent is MemberAccessExpressionSyntax { Name.Identifier.ValueText: "Stop", Parent: InvocationExpressionSyntax { Parent: ExpressionStatementSyntax } };

    private static bool FollowsDirectly(SyntaxNode stop, SyntaxNode read)
    {
        var next = read.FirstAncestorOrSelf<StatementSyntax>()!;
        return next is ExpressionStatementSyntax or LocalDeclarationStatementSyntax or ReturnStatementSyntax && SyntaxQueries.Previous(next) == stop.FirstAncestorOrSelf<StatementSyntax>();
    }
}
