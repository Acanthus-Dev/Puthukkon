using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Performance;

/// <summary>PTK170: string += in loops → StringBuilder.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK170_StringAppendAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK170)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities) =>
        context.RegisterOperationAction(
            c =>
            {
                var append = (ICompoundAssignmentOperation)c.Operation;
                if (append is not { OperatorKind: BinaryOperatorKind.Add, Type.SpecialType: SpecialType.System_String, Target: ILocalReferenceOperation { Local: var local } } || !append.IsInLoop()
                    || append.Syntax is not AssignmentExpressionSyntax syntax || local.DeclaringSyntaxReferences.Length != 1)
                {
                    return;
                }

                // The outermost loop that does not contain the declaration decides.
                var declaration = local.DeclaringSyntaxReferences[0].GetSyntax(c.CancellationToken);
                var loop = append.Ancestors().OfType<ILoopOperation>().LastOrDefault(l => !l.Syntax.Span.Contains(declaration.Span));
                if (loop is null)
                    return;

                var canFix = CanFix(declaration, local, loop.Syntax, append.SemanticModel!, c.CancellationToken);
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canFix ? "Builder" : null, [local.Name, canFix ? Suffix.None : Suffix.NoFix("the text is used in another way too")]));
            },
            OperationKind.CompoundAssignment);

    // Append has overloads with another meaning, e.g. char[] adds the characters and not the type name.
    private static bool IsAppendedAsText(ExpressionSyntax value, SemanticModel model, CancellationToken ct) =>
        model.GetTypeInfo(value, ct).Type is null or { SpecialType: not SpecialType.None } or { TypeKind: TypeKind.Enum };

    private static bool CanFix(SyntaxNode declaration, ILocalSymbol local, SyntaxNode loop, SemanticModel model, CancellationToken ct)
    {
        if (declaration is not VariableDeclaratorSyntax { Initializer.Value: var initial, Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: LocalDeclarationStatementSyntax } } || local.IsRef
            || model.GetConstantValue(initial, ct) is not { HasValue: true, Value: "" } && model.GetSymbolInfo(initial, ct).Symbol is not { Name: "Empty", ContainingType.SpecialType: SpecialType.System_String })
        {
            return false;
        }

        foreach (var use in SyntaxQueries.References(SyntaxQueries.MemberScope(declaration), local, model, ct))
        {
            if (use.Parent is AssignmentExpressionSyntax assignment && assignment.Left == use)
            {
                if (!assignment.IsKind(SyntaxKind.AddAssignmentExpression) || assignment.Parent is not ExpressionStatementSyntax || !IsAppendedAsText(assignment.Right, model, ct) || SyntaxQueries.References(assignment.Right, local, model, ct).Any())
                    return false;
            }
            else if (loop.Span.Contains(use.Span) || use.SpanStart < loop.SpanStart || use.Parent is ArgumentSyntax { RefKindKeyword.RawKind: not 0 }
                || use.Ancestors().TakeWhile(a => a is not StatementSyntax).Any(a => a is AnonymousFunctionExpressionSyntax) || use.Parent is InvocationExpressionSyntax { Expression: IdentifierNameSyntax { Identifier.ValueText: "nameof" } })
            {
                return false;
            }
        }

        return true;
    }
}
