using System;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Config;

/// <summary>PTK033: Hard-coded connection strings and secrets → configuration / Key Vault.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK033_HardCodedSecretAnalyzer() : PuthukkonAnalyzer(Descriptors.PTK033)
{
    private static readonly RegexOptions Flags = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;
    private static readonly Regex Password = new(@"(^|;)\s*(password|pwd)\s*=\s*(?<value>[^;]+)", Flags);
    private static readonly Regex Server = new(@"(^|;)\s*(server|data source|host|addr|address)\s*=\s*[^;]+", Flags);
    private static readonly Regex Database = new(@"(^|;)\s*(database|initial catalog)\s*=\s*[^;]+", Flags);
    private static readonly Regex Key = new(@"(^|;)\s*(AccountKey|SharedAccessKey|SharedAccessSignature)\s*=\s*(?<value>[^;]+)", Flags);
    private static readonly Regex UrlLogin = new(@"^[a-z][a-z0-9+.-]*://[^/\s:@]+:(?<value>[^/\s@]+)@", Flags);

    protected override void Start(CompilationStartAnalysisContext context, CompilationCapabilities capabilities) =>
        context.RegisterSyntaxNodeAction(
            c =>
            {
                var literal = (LiteralExpressionSyntax)c.Node;
                if (Classify(literal.Token.ValueText) is { } kind)
                    c.ReportDiagnostic(Finding(literal.GetLocation(), null, [kind], properties: (DiagnosticProperties.Sensitive, null)));
            },
            SyntaxKind.StringLiteralExpression);

    private static string? Classify(string text)
    {
        if (text.Length < 12)
            return null;
        if (text.StartsWith("-----BEGIN", StringComparison.Ordinal))
            return text.Contains("PRIVATE KEY-----") ? "a private key" : null;
        if (text.Contains("://") && IsReal(UrlLogin.Match(text)))
            return "a URL with a password";
        if (!text.Contains("="))
            return null;
        if (IsReal(Key.Match(text)))
            return "a storage or service bus key";
        if (!Server.IsMatch(text))
            return null;
        if (IsReal(Password.Match(text)))
            return "a connection string with a password";
        return Database.IsMatch(text) ? "a connection string" : null;
    }

    private static bool IsReal(Match match)
    {
        var value = match.Groups["value"].Value.Trim();
        return match.Success && value.Length > 0 && value[0] is not ('{' or '<' or '$' or '%' or '#') && value.Trim('*', '.', 'x', 'X').Length > 0;
    }
}
