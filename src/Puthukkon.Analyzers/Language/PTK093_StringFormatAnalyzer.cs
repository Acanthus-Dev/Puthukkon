using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK093: string.Format → interpolated string.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK093_StringFormatAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK093)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (capabilities.LanguageVersion < LanguageVersion.CSharp6)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (call.IsDiscarded() || call.TargetMethod is not { Name: "Format", ContainingType.SpecialType: SpecialType.System_String } || call.TargetMethod.Parameters[0].Type.SpecialType != SpecialType.System_String
                    || call.Syntax is not InvocationExpressionSyntax { ArgumentList.Arguments: { Count: >= 2 } arguments } syntax || arguments.Any(a => a.NameColon is not null)
                    || arguments[0].Expression is not LiteralExpressionSyntax format)
                {
                    return;
                }

                // string.Format("{0}", array) spreads the array.
                var isSpread = arguments.Count == 2 && call.SemanticModel!.GetTypeInfo(arguments[1].Expression, c.CancellationToken).Type is IArrayTypeSymbol;
                var text = isSpread ? null : InterpolatedText.TryCreate(format.Token.Text, arguments.Skip(1).Select(a => a.Expression).ToList());
                c.ReportDiagnostic(Finding(
                    syntax.GetLocation(), text is null ? null : "Interpolate", [text is null ? Suffix.NoFix("a value is too complex") : Suffix.None], properties: (DiagnosticProperties.Extra, text)));
            },
            OperationKind.Invocation);
    }
}
