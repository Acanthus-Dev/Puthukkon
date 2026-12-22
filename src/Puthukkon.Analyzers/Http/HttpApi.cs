using System;
using Microsoft.CodeAnalysis;

namespace Puthukkon.Analyzers.Http;

/// <summary>What the HTTP rules know about <c>HttpClient</c>, in one place.</summary>
public static class HttpApi
{
    /// <summary>Metadata name of <c>HttpClient</c>.</summary>
    public const string HttpClient = "System.Net.Http.HttpClient";

    /// <summary>Methods that change a header collection.</summary>
    public static readonly string[] HeaderMutators = ["Add", "Remove", "Clear", "TryAddWithoutValidation", "ParseAdd", "TryParseAdd"];

    /// <summary>True for the <c>HttpClient</c> methods that send a request.</summary>
    public static bool Sends(IMethodSymbol method) =>
        method.Name.StartsWith("Get", StringComparison.Ordinal) || method.Name.StartsWith("Send", StringComparison.Ordinal)
        || method.Name is "PostAsync" or "PutAsync" or "PatchAsync" or "DeleteAsync";
}
