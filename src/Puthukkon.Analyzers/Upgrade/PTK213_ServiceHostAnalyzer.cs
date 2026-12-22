using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK213: WCF ServiceHost → CoreWCF or gRPC.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK213_ServiceHostAnalyzer() : UsageAnalyzer(Descriptors.PTK213, Usage.New("System.ServiceModel.ServiceHost"), Usage.New("System.ServiceModel.Web.WebServiceHost"));
