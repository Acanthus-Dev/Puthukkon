using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Logging;

/// <summary>PTK071: formatted log message → structured message template.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK071_FormattedLogMessageAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK071)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.GetType("Microsoft.Extensions.Logging.LoggerExtensions") is not { } extensions)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod.ReducedFrom ?? call.TargetMethod;
                if (!method.ContainingType.Is(extensions) || call.Syntax is not InvocationExpressionSyntax syntax)
                    return;

                var argument = call.Arguments.FirstOrDefault(a => a.Parameter?.Name is "message" or "messageFormat");
                if (argument?.Value.Syntax is not ExpressionSyntax message || !IsFormatted(message, call.SemanticModel!, c.CancellationToken))
                    return;

                var hasArguments = call.Arguments.Any(a => a.Parameter is { IsParams: true } && a.ArgumentKind != ArgumentKind.ParamArray)
                    || call.Arguments.Any(a => a.Parameter is { IsParams: true } && a.Value is IArrayCreationOperation { Initializer.ElementValues.IsEmpty: false });
                var suffix = hasArguments
                    ? Suffix.NoFix("the call already has template arguments")
                    : SyntaxQueries.HasDirectives(syntax) || LogMessageTemplate.TryCreate(message, call.SemanticModel!, c.CancellationToken) is null
                        ? Suffix.NoFix("a value cannot be passed as an argument")
                        : Suffix.None;
                c.ReportDiagnostic(Finding(message.GetLocation(), suffix.Length == 0 ? "Template" : null, [method.Name, suffix]));
            },
            OperationKind.Invocation);
    }

    private static bool IsFormatted(ExpressionSyntax message, SemanticModel model, System.Threading.CancellationToken ct)
    {
        if (model.GetConstantValue(message, ct).HasValue)
            return false;

        return SyntaxQueries.Unwrap(message) switch
        {
            InterpolatedStringExpressionSyntax i => i.Contents.OfType<InterpolationSyntax>().Any(),
            // Require a literal part: "a + b" of two variables is not a message we can template.
            BinaryExpressionSyntax b => b.IsKind(SyntaxKind.AddExpression) && b.DescendantNodes(n => n is BinaryExpressionSyntax or ParenthesizedExpressionSyntax)
                .Any(n => n.IsKind(SyntaxKind.StringLiteralExpression) || n is InterpolatedStringExpressionSyntax),
            _ => false,
        };
    }
}
