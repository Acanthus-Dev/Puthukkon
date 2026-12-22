using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Language;

/// <summary>PTK174: Small IComparer&lt;T&gt; classes → Comparer&lt;T&gt;.Create.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK174_ComparerClassAnalyzer() : UsageAnalyzer(Descriptors.PTK174, Usage.Derive("System.Collections.Generic.IComparer`1"))
{
    protected override bool Accepts(INamedTypeSymbol type, CompilationCapabilities capabilities)
    {
        var members = type.GetMembers().Where(m => !m.IsImplicitlyDeclared).ToList();
        return type.TypeKind == TypeKind.Class && type.Interfaces.Length == 1 && members.Count == 1 && members[0] is IMethodSymbol { Name: "Compare", DeclaringSyntaxReferences: { Length: 1 } declarations }
            && declarations[0].GetSyntax() is MethodDeclarationSyntax method && (method.ExpressionBody is not null || method.Body?.Statements is { Count: 1 } statements && statements[0] is ReturnStatementSyntax);
    }
}
