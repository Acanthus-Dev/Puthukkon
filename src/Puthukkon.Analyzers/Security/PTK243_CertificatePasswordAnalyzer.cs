using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Security;

/// <summary>PTK243: Certificate file with a password in code → Key Vault / managed identity.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK243_CertificatePasswordAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK243)
{
    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities)
    {
        var certificate = capabilities.GetType("System.Security.Cryptography.X509Certificates.X509Certificate2");
        var loader = capabilities.GetType("System.Security.Cryptography.X509Certificates.X509CertificateLoader");
        context.RegisterOperationAction(
            c =>
            {
                var (type, arguments) = c.Operation switch
                {
                    IObjectCreationOperation creation => (creation.Constructor?.ContainingType, creation.Arguments),
                    IInvocationOperation call => (call.TargetMethod.ContainingType, call.Arguments),
                    _ => default,
                };
                if ((type.Is(certificate) || type.Is(loader)) && arguments.ArgumentFor("password") is { ConstantValue: { HasValue: true, Value: string { Length: > 0 } } } password)
                    c.ReportDiagnostic(Finding(password.Syntax.GetLocation(), null, [], properties: (DiagnosticProperties.Sensitive, null)));
            },
            OperationKind.ObjectCreation, OperationKind.Invocation);
    }
}
