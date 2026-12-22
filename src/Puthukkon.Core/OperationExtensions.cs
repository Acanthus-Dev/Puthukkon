using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;

namespace Puthukkon.Core;

/// <summary>Small operation tree queries shared by the rules.</summary>
public static class OperationExtensions
{
    /// <summary>True when the value is not used. Such a statement stops compiling when the fix turns it into a plain expression.</summary>
    public static bool IsDiscarded(this IOperation operation) => operation.Consumer() is IExpressionStatementOperation;

    /// <summary>The value below implicit and explicit conversions and parentheses.</summary>
    public static IOperation Unwrapped(this IOperation operation)
    {
        while (true)
        {
            switch (operation)
            {
                case IConversionOperation conversion:
                    operation = conversion.Operand;
                    break;
                case IParenthesizedOperation parenthesized:
                    operation = parenthesized.Operand;
                    break;
                default:
                    return operation;
            }
        }
    }

    /// <summary>The first operation around this one that is no conversion or parenthesis.</summary>
    public static IOperation? Consumer(this IOperation operation)
    {
        var parent = operation.Parent;
        while (parent is IConversionOperation or IParenthesizedOperation)
            parent = parent.Parent;
        return parent;
    }

    /// <summary>The outermost operation: the body of the member.</summary>
    public static IOperation Outermost(this IOperation operation)
    {
        while (operation.Parent is not null)
            operation = operation.Parent;
        return operation;
    }

    /// <summary>True when the operation runs once per iteration of a loop in the same function.</summary>
    public static bool IsInLoop(this IOperation operation)
    {
        for (var (child, parent) = (operation, operation.Parent); parent is not null; (child, parent) = (parent, parent.Parent))
        {
            if (parent is ILoopOperation loop && loop.Body == child)
                return true;
            if (parent is IAnonymousFunctionOperation or ILocalFunctionOperation)
                return false;
        }

        return false;
    }

    /// <summary>True when the operation is inside a lambda or anonymous method.</summary>
    public static bool IsInLambda(this IOperation operation) => operation.Ancestors().Any(a => a is IAnonymousFunctionOperation);

    /// <summary>All operations around this one, from the inside out.</summary>
    public static IEnumerable<IOperation> Ancestors(this IOperation operation)
    {
        for (var parent = operation.Parent; parent is not null; parent = parent.Parent)
            yield return parent;
    }

    /// <summary>The field, property, parameter or local an expression names, or null.</summary>
    public static ISymbol? ReferencedSymbol(this IOperation? operation) => operation?.Unwrapped() switch
    {
        IMemberReferenceOperation m => m.Member,
        IParameterReferenceOperation p => p.Parameter,
        ILocalReferenceOperation l => l.Local,
        _ => null,
    };

    /// <summary>The argument passed for a parameter, or null when it is missing or a default value.</summary>
    public static IOperation? ArgumentFor(this IEnumerable<IArgumentOperation> arguments, string parameter) =>
        arguments.FirstOrDefault(a => a.ArgumentKind != ArgumentKind.DefaultValue && a.Parameter?.Name == parameter)?.Value;

    /// <summary>The receiver of a call, also for extension methods.</summary>
    public static IOperation? Receiver(this IInvocationOperation call) =>
        call.Instance ?? (call.TargetMethod.IsExtensionMethod ? call.Arguments.FirstOrDefault(a => a.Parameter?.Ordinal == 0)?.Value : null);
}
