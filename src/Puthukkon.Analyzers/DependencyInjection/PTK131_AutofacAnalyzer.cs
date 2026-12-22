using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.Diagnostics;
using Puthukkon.Core;

namespace Puthukkon.Analyzers.DependencyInjection;

/// <summary>PTK131: Autofac with basic registrations → Microsoft.Extensions.DependencyInjection.</summary>
[DiagnosticAnalyzer(LanguageNames.CSharp)]
public sealed class PTK131_AutofacAnalyzer() : UsageAnalyzer(Descriptors.PTK131, Usage.New("Autofac.ContainerBuilder"))
{
    private static readonly HashSet<string> AutofacOnly = new(StringComparer.Ordinal)
    {
        "RegisterModule", "RegisterAssemblyModules", "RegisterAssemblyTypes", "RegisterAssemblyOpenGenericTypes", "RegisterSource", "RegisterDecorator", "RegisterGenericDecorator",
        "RegisterComposite", "RegisterAdapter", "RegisterCallback", "RegisterBuildCallback", "Keyed", "Named", "WithParameter", "WithParameters", "WithProperty", "PropertiesAutowired",
        "EnableInterfaceInterceptors", "EnableClassInterceptors", "InterceptedBy", "InstancePerMatchingLifetimeScope", "InstancePerOwned", "OnActivated", "OnActivating",
        "OnRelease", "OnPreparing", "WithMetadata", "AutoActivate", "Populate",
    };

    protected override bool Accepts(IOperation operation, ISymbol containing, CompilationCapabilities capabilities) =>
        operation.Syntax.FirstAncestorOrSelf<TypeDeclarationSyntax>() is not { } type
        || !type.DescendantNodes().OfType<SimpleNameSyntax>().Any(n => AutofacOnly.Contains(n.Identifier.ValueText));
}
