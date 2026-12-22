using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Security;

/// <summary>PTK244: ClientSecretCredential / ClientCertificateCredential → ManagedIdentityCredential.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK244_AzureSecretCredentialAnalyzer() : UsageAnalyzer(Descriptors.PTK244, Usage.New("Azure.Identity.ClientSecretCredential"), Usage.New("Azure.Identity.ClientCertificateCredential"));
