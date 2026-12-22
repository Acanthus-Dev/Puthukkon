using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Data;

/// <summary>PTK061: SQL text built from values → parameterized query.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK061_ConcatenatedSqlAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK061)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var command = capabilities.GetType("System.Data.IDbCommand");
        var adapter = capabilities.GetType("System.Data.IDataAdapter");
        if (command is null)
            return;

        context.RegisterOperationAction(
            c =>
            {
                var assignment = (ISimpleAssignmentOperation)c.Operation;
                if (assignment.Target is IPropertyReferenceOperation { Property: { Name: "CommandText", ContainingType: var type } } && type.IsOrInherits(command))
                    Check(c, assignment.Value);
            },
            OperationKind.SimpleAssignment);
        context.RegisterOperationAction(
            c =>
            {
                var creation = (IObjectCreationOperation)c.Operation;
                if (creation.Type.IsOrInherits(command) || creation.Type.IsOrInherits(adapter))
                {
                    var text = creation.Arguments.FirstOrDefault(a => a.Parameter is { Ordinal: 0, Type.SpecialType: SpecialType.System_String });
                    if (text is not null)
                        Check(c, text.Value);
                }
            },
            OperationKind.ObjectCreation);
    }

    private void Check(OperationAnalysisContext context, IOperation value)
    {
        value = FollowLocal(value);
        if (Parts(value).FirstOrDefault(IsUnsafe) is { } part)
            context.ReportDiagnostic(Finding(value.Syntax.GetLocation(), null, [part.Syntax.ToString()]));
    }

    // var sql = "..." + x; cmd.CommandText = sql;   only when the local is written once.
    private static IOperation FollowLocal(IOperation value)
    {
        if (value is not ILocalReferenceOperation { Local: var local })
            return value;

        var root = value;
        while (root.Parent is not null)
            root = root.Parent;

        IOperation? initializer = null;
        foreach (var operation in root.Descendants())
        {
            switch (operation)
            {
                case IVariableDeclaratorOperation declarator when local.Is(declarator.Symbol):
                    initializer = declarator.GetVariableInitializer()?.Value;
                    break;
                case IAssignmentOperation { Target: ILocalReferenceOperation target } when local.Is(target.Local):
                    return value;
            }
        }

        return initializer ?? value;
    }

    /// <summary>The values glued together; empty when the text is not built from parts.</summary>
    private static IEnumerable<IOperation> Parts(IOperation value)
    {
        switch (value)
        {
            case IBinaryOperation { OperatorKind: BinaryOperatorKind.Add, Type.SpecialType: SpecialType.System_String } add:
                return Operands(add);
            case IInterpolatedStringOperation interpolated:
                return interpolated.Parts.OfType<IInterpolationOperation>().Select(p => p.Expression);
            case IInvocationOperation { TargetMethod: { Name: "Format" or "Concat", ContainingType.SpecialType: SpecialType.System_String } } call:
                return call.Arguments.SelectMany(a => a.Value is IArrayCreationOperation { Initializer: { } array } ? array.ElementValues.AsEnumerable() : [a.Value]);
            default:
                return [];
        }
    }

    private static IEnumerable<IOperation> Operands(IOperation value)
    {
        value = Unconvert(value);
        if (value is IBinaryOperation { OperatorKind: BinaryOperatorKind.Add, Type.SpecialType: SpecialType.System_String } add)
            return Operands(add.LeftOperand).Concat(Operands(add.RightOperand));
        return value is IInterpolatedStringOperation ? Parts(value) : [value];
    }

    private static IOperation Unconvert(IOperation value)
    {
        while (value is IConversionOperation { IsImplicit: true } conversion)
            value = conversion.Operand;
        return value;
    }

    private static bool IsUnsafe(IOperation part)
    {
        part = Unconvert(part);
        if (part.ConstantValue.HasValue || part.Type is not { } type)
            return false;
        // string.Format takes the culture first.
        if (type.AllInterfaces.Any(i => i.IsNamed("System", "IFormatProvider")) || type.IsNamed("System", "IFormatProvider"))
            return false;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
            type = nullable.TypeArguments[0];

        // Numbers, bool, Guid and enums cannot break out of the statement.
        return type.TypeKind != TypeKind.Enum
            && type.SpecialType is not (>= SpecialType.System_Boolean and <= SpecialType.System_Double and not SpecialType.System_Char)
            && !type.IsNamed("System", "Guid")
            && !(part is IFieldReferenceOperation { Field: { IsStatic: true, IsReadOnly: true } field } && field.Type.SpecialType == SpecialType.System_String);
    }
}
