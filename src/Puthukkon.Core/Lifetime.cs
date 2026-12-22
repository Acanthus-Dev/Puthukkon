using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Operations;

namespace Puthukkon.Core;

/// <summary>Finds expensive objects that are created again on every call instead of being shared.</summary>
public static class Lifetime
{
    /// <summary>
    /// True when the created object only lives as long as the method: it is not stored in a field or property, not
    /// returned, and not created by a static constructor or the program entry point.
    /// </summary>
    public static bool IsPerCall(IOperation creation, ISymbol containing, IMethodSymbol? entryPoint)
    {
        if (containing is not IMethodSymbol method || method.Is(entryPoint) || method.MethodKind == MethodKind.StaticConstructor)
            return false;

        for (var parent = creation.Parent; parent is not null; parent = parent.Parent)
        {
            switch (parent)
            {
                case IConversionOperation or ICoalesceOperation or IParenthesizedOperation or IObjectOrCollectionInitializerOperation or IAwaitOperation:
                    continue;
                case ISimpleAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }:
                case ICoalesceAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }:
                case IReturnOperation:
                    return false;
                case IVariableInitializerOperation { Parent: IVariableDeclaratorOperation declarator }:
                    return !Escapes(declarator.Symbol, creation);
                default:
                    return parent.Syntax.FirstAncestorOrSelf<BaseFieldDeclarationSyntax>() is null;
            }
        }

        return true;
    }

    // var client = new HttpClient(); ... return client;  or  _client = client;
    private static bool Escapes(ILocalSymbol local, IOperation creation)
    {
        var root = creation;
        while (root.Parent is not null)
            root = root.Parent;

        return root.Descendants().OfType<ILocalReferenceOperation>().Where(r => local.Is(r.Local)).Any(r =>
        {
            var parent = r.Parent is IConversionOperation conversion ? conversion.Parent : r.Parent;
            return parent is IReturnOperation
                or ISimpleAssignmentOperation { Target: IFieldReferenceOperation or IPropertyReferenceOperation }
                or IObjectOrCollectionInitializerOperation;
        });
    }
}
