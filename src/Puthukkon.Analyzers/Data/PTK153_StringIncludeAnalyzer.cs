using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK153: Include("Nav") → Include(x =&gt; x.Nav).</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK153_StringIncludeAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK153)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        if (EntityFramework.TryCreate(capabilities) is null)
            return;

        var enumerable = capabilities.GetType("System.Collections.IEnumerable");
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                var method = call.TargetMethod;
                var isCore = method.IsInNamespace("Microsoft.EntityFrameworkCore");
                if (method.Name != "Include" || !(isCore || method.IsInNamespace("System.Data.Entity"))
                    || call.Arguments.LastOrDefault() is not { Value.ConstantValue: { HasValue: true, Value: string path } } argument
                    || (call.Receiver()?.Unwrapped().Type is not INamedTypeSymbol receiver) || EntityOf(receiver) is not { } entity)
                {
                    return;
                }

                if (Resolve(entity, path, out var throughCollection) is false)
                    return;

                var isStored = call.Consumer() is IVariableInitializerOperation { Parent: IVariableDeclaratorOperation { Syntax.Parent: VariableDeclarationSyntax { Type.IsVar: true } } };
                var reason = throughCollection ? "the path goes through a collection" : isStored ? "the type of the variable would change" : null;
                c.ReportDiagnostic(Finding(
                    argument.Syntax.GetLocation(), reason is null ? "Lambda" : null, [path, reason is null ? Suffix.None : Suffix.NoFix(reason)],
                    properties: [(DiagnosticProperties.Name, path), (DiagnosticProperties.Extra, isCore ? "Microsoft.EntityFrameworkCore" : "System.Data.Entity")]));
            },
            OperationKind.Invocation);

        bool Resolve(ITypeSymbol type, string path, out bool throughCollection)
        {
            throughCollection = false;
            foreach (var segment in path.Split('.'))
            {
                if (type.SpecialType != SpecialType.System_String && type.IsOrInherits(enumerable))
                {
                    throughCollection = true;
                    return true;
                }

                IPropertySymbol? property = null;
                for (var current = type; current is not null && property is null; current = current.BaseType)
                    property = current.GetMembers(segment).OfType<IPropertySymbol>().FirstOrDefault(p => p.DeclaredAccessibility == Accessibility.Public);
                if (property is null)
                    return false;
                type = property.Type;
            }

            return true;
        }
    }

    private static ITypeSymbol? EntityOf(INamedTypeSymbol query) =>
        query is { Name: "IQueryable", TypeArguments.Length: 1 }
            ? query.TypeArguments[0]
            : query.AllInterfaces.FirstOrDefault(i => i is { Name: "IQueryable", TypeArguments.Length: 1 })?.TypeArguments[0];
}
