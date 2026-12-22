using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.IO;

/// <summary>PTK282: Directory.GetFiles in loops → EnumerateFiles.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK282_GetFilesAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK282)
{
    private static readonly string[] Changing = ["Delete", "Move", "Copy", "Create", "Write", "Append", "Replace", "Encrypt", "Decrypt", "Extract"];

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var folders = new[] { capabilities.GetType("System.IO.Directory"), capabilities.GetType("System.IO.DirectoryInfo") };
        context.RegisterOperationAction(
            c =>
            {
                var call = (IInvocationOperation)c.Operation;
                if (Replacement(call.TargetMethod.Name) is not { } replacement || !folders.Any(f => call.TargetMethod.ContainingType.Is(f)) || call.Syntax is not InvocationExpressionSyntax { Expression: MemberAccessExpressionSyntax })
                    return;

                bool canFix;
                switch (call.Consumer())
                {
                    case IForEachLoopOperation loop when loop.Collection.Syntax.Span.Contains(call.Syntax.Span):
                        canFix = !MayChangeFolder(loop);
                        break;
                    case IArgumentOperation { Parent: IInvocationOperation { TargetMethod: { IsExtensionMethod: true, Name: "Any" or "First" or "FirstOrDefault" or "Take" } linq } query } when linq.IsInNamespace("System.Linq"):
                        // Take is lazy: the folder is read when the result is used.
                        canFix = linq.Name != "Take" || query.Consumer() switch
                        {
                            IForEachLoopOperation loop => !MayChangeFolder(loop),
                            IArgumentOperation { Parent: IInvocationOperation { TargetMethod: { Name: "ToList" or "ToArray" } list } } => list.IsInNamespace("System.Linq"),
                            _ => false,
                        };
                        break;
                    default:
                        return;
                }

                c.ReportDiagnostic(Finding(call.Syntax.GetLocation(), canFix ? "Enumerate" : null, [replacement, canFix ? Suffix.None : Suffix.NoFix("the folder may change while it is read")], properties: (DiagnosticProperties.Name, replacement)));
            },
            OperationKind.Invocation);
    }

    private static string? Replacement(string method) => method switch
    {
        "GetFiles" => "EnumerateFiles",
        "GetDirectories" => "EnumerateDirectories",
        "GetFileSystemEntries" => "EnumerateFileSystemEntries",
        "GetFileSystemInfos" => "EnumerateFileSystemInfos",
        _ => null,
    };

    private static bool MayChangeFolder(IForEachLoopOperation loop) => loop.Body.Descendants().Any(MayChangeFolder);

    private static bool MayChangeFolder(IOperation operation) => operation switch
    {
        IInvocationOperation { TargetMethod: var method } => method.Locations.Any(l => l.IsInSource) || method.MethodKind == MethodKind.DelegateInvoke
            || method.ContainingType.TypeKind != TypeKind.Interface && method.IsInNamespace("System.IO") && Changing.Any(n => method.Name.IndexOf(n, StringComparison.Ordinal) >= 0),
        IObjectCreationOperation { Type: var type } => type.IsInNamespace("System.IO") && type?.Name is "FileStream" or "StreamWriter" || type?.Locations.Any(l => l.IsInSource) == true,
        _ => false,
    };
}
