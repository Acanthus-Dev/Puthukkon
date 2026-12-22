using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.IO;

/// <summary>PTK280: StreamReader + ReadToEnd → File.ReadAllText.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK280_ReaderBoilerplateAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK280)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var reader = capabilities.GetType("System.IO.StreamReader");
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (!creation.Type.Is(reader) || creation.Constructor is not { Parameters: { Length: 1 or 2 } parameters } || parameters[0].Type.SpecialType != SpecialType.System_String
                    || parameters.Length == 2 && parameters[1].Type.Name != "Encoding" || creation.Syntax is not ObjectCreationExpressionSyntax syntax
                    || syntax.Parent is not EqualsValueClauseSyntax { Parent: VariableDeclaratorSyntax { Parent: VariableDeclarationSyntax { Variables.Count: 1, Parent: var owner } } declarator }
                    || creation.SemanticModel!.GetDeclaredSymbol(declarator, c.CancellationToken) is not ILocalSymbol local)
                {
                    return;
                }

                var next = owner switch
                {
                    UsingStatementSyntax u => SyntaxQueries.SingleStatement(u.Statement),
                    LocalDeclarationStatementSyntax { UsingKeyword.RawKind: not 0 } l when SyntaxQueries.Siblings(l) is var siblings && siblings.IndexOf(l) + 1 is var index && index < siblings.Count => siblings[index],
                    _ => null,
                };
                var uses = SyntaxQueries.References(SyntaxQueries.MemberScope(declarator), local, creation.SemanticModel!, c.CancellationToken).ToList();
                if (next is not (ReturnStatementSyntax or ExpressionStatementSyntax or LocalDeclarationStatementSyntax) || uses.Count != 1 || !next.Span.Contains(uses[0].Span)
                    || uses[0].Parent is not MemberAccessExpressionSyntax { Name.Identifier.ValueText: "ReadToEnd" or "ReadToEndAsync", Parent: InvocationExpressionSyntax { ArgumentList.Arguments.Count: 0 } call } access
                    || uses[0].Ancestors().TakeWhile(a => a != next).Any(a => a is AnonymousFunctionExpressionSyntax))
                {
                    return;
                }

                // A variable declared inside the using block would move into the surrounding scope.
                var isAsync = access.Name.Identifier.ValueText == "ReadToEndAsync";
                var name = isAsync ? "ReadAllTextAsync" : "ReadAllText";
                var canFix = capabilities.HasMember("System.IO.File", name) && (!isAsync || call.Parent is AwaitExpressionSyntax) && !(owner is UsingStatementSyntax && next is LocalDeclarationStatementSyntax);
                c.ReportDiagnostic(Finding(syntax.GetLocation(), canFix ? "ReadAllText" : null, [name, canFix ? Suffix.None : Suffix.NoFix("it does not fit here")], properties: (DiagnosticProperties.Name, name)));
            },
            OperationKind.ObjectCreation);
    }
}
