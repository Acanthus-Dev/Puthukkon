using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Concurrency;

/// <summary>PTK080: <c>lock</c> + <c>Dictionary</c> get-or-add → <c>ConcurrentDictionary</c> / <c>IMemoryCache</c>.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK080_LockedDictionaryCacheAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK080)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var dictionary = capabilities.GetType("System.Collections.Generic.Dictionary`2");
        context.RegisterOperationAction(
            c =>
            {
                var body = ((ILockOperation)c.Operation).Body;
                var lookups = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
                var adds = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
                foreach (var operation in body.Descendants())
                {
                    switch (operation)
                    {
                        case IInvocationOperation { Instance: IFieldReferenceOperation { Field: var field } } call when field.Type.OriginalDefinition.Is(dictionary):
                            if (call.TargetMethod.Name is "TryGetValue" or "ContainsKey")
                                lookups.Add(field);
                            else if (call.TargetMethod.Name is "Add" or "TryAdd")
                                adds.Add(field);
                            break;
                        case ISimpleAssignmentOperation { Target: IPropertyReferenceOperation { Property.IsIndexer: true, Instance: IFieldReferenceOperation { Field: var field } } }
                            when field.Type.OriginalDefinition.Is(dictionary):
                            adds.Add(field);
                            break;
                    }
                }

                lookups.IntersectWith(adds);
                if (lookups.Count == 0 || c.Operation.Syntax is not LockStatementSyntax syntax)
                    return;

                c.ReportDiagnostic(Finding(syntax.LockKeyword.GetLocation(), null, [lookups.Select(f => f.Name).OrderBy(n => n, System.StringComparer.Ordinal).First()]));
            },
            OperationKind.Lock);
    }
}
