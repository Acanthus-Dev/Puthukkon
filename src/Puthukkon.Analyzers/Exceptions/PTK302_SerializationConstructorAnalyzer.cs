using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Exceptions;

/// <summary>PTK302: Exception serialization constructors → remove.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK302_SerializationConstructorAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK302)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var exception = capabilities.GetType("System.Exception")!;
        if (exception.InstanceConstructors.FirstOrDefault(IsSerialization) is not { } root || root.HasAttribute("System", "ObsoleteAttribute"))
            return;

        var baseTypes = new Lazy<HashSet<ISymbol>>(() => new HashSet<ISymbol>(
            context.Compilation.GetSymbolsWithName(_ => true, SymbolFilter.Type).OfType<INamedTypeSymbol>().Select(t => t.BaseType?.OriginalDefinition).OfType<ISymbol>(), SymbolEqualityComparer.Default));
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var constructor = (ConstructorDeclarationSyntax)c.Node;
                if (constructor.ParameterList.Parameters.Count != 2 || constructor.Body is not { Statements.Count: 0 } || constructor.Initializer is not { ArgumentList.Arguments.Count: 2 }
                    || c.SemanticModel.GetDeclaredSymbol(constructor, c.CancellationToken) is not { } symbol || !IsSerialization(symbol) || !symbol.ContainingType.IsOrInherits(exception))
                {
                    return;
                }

                // Without another constructor the class would get a public parameterless one.
                var isNeeded = baseTypes.Value.Contains(symbol.ContainingType.OriginalDefinition) || symbol.ContainingType.InstanceConstructors.Length < 2;
                var canFix = !isNeeded && PuthukkonOptions.For(c.Options, constructor.SyntaxTree).IsAggressive;
                var suffix = canFix ? Suffix.None : isNeeded ? Suffix.NoFix("other code may need it") : Suffix.BehaviourNote;
                c.ReportDiagnostic(Finding(constructor.Identifier.GetLocation(), canFix ? "Remove" : null, [symbol.ContainingType.Name, suffix]));
            },
            SyntaxKind.ConstructorDeclaration);
    }

    private static bool IsSerialization(IMethodSymbol constructor) =>
        constructor.Parameters.Length == 2 && constructor.Parameters[0].Type.IsNamed("System.Runtime.Serialization", "SerializationInfo")
        && constructor.Parameters[1].Type.IsNamed("System.Runtime.Serialization", "StreamingContext");
}
