using System;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK133: Service locator → constructor injection.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK133_ServiceLocatorAnalyzer() : UsageAnalyzer(
    Descriptors.PTK133,
    Usage.Call("System.IServiceProvider", "GetService"),
    Usage.Call("Microsoft.Extensions.DependencyInjection.ServiceProviderServiceExtensions", "GetService", "GetRequiredService", "GetServices"),
    Usage.Call("Unity.IUnityContainer", "Resolve"),
    Usage.Call("Unity.UnityContainerExtensions", "Resolve"),
    Usage.Call("Microsoft.Practices.Unity.IUnityContainer", "Resolve"),
    Usage.Call("Microsoft.Practices.Unity.UnityContainerExtensions", "Resolve"),
    Usage.Call("Autofac.ResolutionExtensions", "Resolve", "ResolveOptional"),
    Usage.Call("Ninject.ResolutionExtensions", "Get", "TryGet"))
{
    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities)
    {
        if (((IInvocationOperation)operation).Receiver()?.Unwrapped() is not IMemberReferenceOperation { Member: var stored } || operation.IsInLambda())
            return false;

        // scope.ServiceProvider is the right way to resolve inside a scope, HttpContext.RequestServices inside a request.
        var type = containing.ContainingType;
        return stored.Name is not ("ServiceProvider" or "RequestServices" or "Services") && type is not null && !type.IsOrInherits(capabilities.GetType("System.IServiceProvider"))
            && !type.Name.EndsWith("Factory", StringComparison.Ordinal) && !type.Name.EndsWith("Middleware", StringComparison.Ordinal);
    }
}
