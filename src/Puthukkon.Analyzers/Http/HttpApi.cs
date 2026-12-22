using System;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Analyzers.Table;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.Http;

/// <summary>What the HTTP rules know about <c>HttpClient</c>, in one place.</summary>
public static class HttpApi
{
    /// <summary>Metadata name of <c>HttpClient</c>.</summary>
    public const string HttpClient = "System.Net.Http.HttpClient";

    /// <summary>Methods that change a header collection.</summary>
    public static readonly string[] HeaderMutators = ["Add", "Remove", "Clear", "TryAddWithoutValidation", "ParseAdd", "TryParseAdd"];

    /// <summary>
    /// The new client manages its own connections: not <c>disposeHandler: false</c>, and no handler that comes in from
    /// a parameter or field (the owner of that handler decides how connections are pooled, typical for tests).
    /// </summary>
    public static bool OwnsItsConnections(IObjectCreationOperation creation, RuleContext context) =>
        !creation.Arguments.Any(a => a.Parameter?.Name == "disposeHandler" && a.Value.ConstantValue is { HasValue: true, Value: false })
        && !creation.Arguments.Any(a => a.Parameter?.Name == "handler"
            && (a.Value is IConversionOperation conversion ? conversion.Operand : a.Value) is IParameterReferenceOperation or IFieldReferenceOperation);

    /// <summary>PTK003's advice: the factory, or one shared client, depending on the options and the framework.</summary>
    public static object[] SharedClientAdvice(IObjectCreationOperation creation, RuleContext context) =>
    [
        PuthukkonOptions.For(context.Options, creation.Syntax.SyntaxTree).PreferHttpClientFactory
            ? "inject it through IHttpClientFactory (services.AddHttpClient)"
            : context.Capabilities.HasMember("System.Net.Http.SocketsHttpHandler", "PooledConnectionLifetime")
                ? "share one static instance with SocketsHttpHandler.PooledConnectionLifetime"
                : "share one static instance",
    ];

    /// <summary>True for the <c>HttpClient</c> methods that send a request.</summary>
    public static bool Sends(IMethodSymbol method) =>
        method.Name.StartsWith("Get", StringComparison.Ordinal) || method.Name.StartsWith("Send", StringComparison.Ordinal)
        || method.Name is "PostAsync" or "PutAsync" or "PatchAsync" or "DeleteAsync";
}
