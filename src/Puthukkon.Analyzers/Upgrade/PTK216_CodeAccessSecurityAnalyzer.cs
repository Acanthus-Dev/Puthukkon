using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Upgrade;

/// <summary>PTK216: Code Access Security → remove.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK216_CodeAccessSecurityAnalyzer() : UsageAnalyzer(
    Descriptors.PTK216,
    Usage.Attribute("System.Security.Permissions.SecurityPermissionAttribute"), Usage.Attribute("System.Security.Permissions.PermissionSetAttribute"),
    Usage.Attribute("System.Security.Permissions.FileIOPermissionAttribute"), Usage.Attribute("System.Security.Permissions.ReflectionPermissionAttribute"),
    Usage.Attribute("System.Security.Permissions.EnvironmentPermissionAttribute"), Usage.Attribute("System.Security.Permissions.RegistryPermissionAttribute"),
    Usage.Attribute("System.Security.Permissions.UIPermissionAttribute"), Usage.New("System.Security.PermissionSet"))
{
    protected override bool SkipObsolete => true;
}
