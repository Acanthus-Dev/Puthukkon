using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;
using Microsoft.CodeAnalysis.Operations;
using Puthukkon.Analyzers.Table;

namespace Puthukkon.Analyzers.Tests.Core;

/// <summary>Each shared check of the rule table, on its own: a test rule made of the check reports what it accepts.</summary>
public class SharedCheckTests
{
#pragma warning disable RS2008 // A test rule, not shipped.
    private static readonly DiagnosticDescriptor Probe = new("TEST01", "Probe", "{0}", "Test", DiagnosticSeverity.Warning, isEnabledByDefault: true);
#pragma warning restore RS2008

    /// <summary>The code of every finding, in source order.</summary>
    private static async Task<string[]> FindAsync(TableRule rule, string source) =>
        [.. (await Analyze.RunAsync(new TableRulesAnalyzer(rule), source))
            .OrderBy(d => d.Location.SourceSpan.Start).ThenBy(d => d.Location.SourceSpan.Length)
            .Select(d => d.Location.SourceTree!.GetText().ToString(d.Location.SourceSpan))];

    private static CheckRule<IObjectCreationOperation> NewList() =>
        Rule.On<IObjectCreationOperation>(Probe, OperationKind.ObjectCreation).Requires("System.Collections.Generic.List`1").Where((o, c) => o.Type!.OriginalDefinition.Equals(c.RequiredType, SymbolEqualityComparer.Default));

    [Fact]
    public async Task CreatedPerCall_skips_shared_and_returned_objects() => Assert.Equal(
        ["new List<int>()"],
        await FindAsync(NewList().Where(When.CreatedPerCall), """
            using System.Collections.Generic;
            class C
            {
                List<int> _field = new List<int>();
                static readonly List<int> Shared;
                static C() { Shared = new List<int>(); }
                void Local() { var l = new List<int>(); l.Add(1); }
                List<int> Returned() { var l = new List<int>(); return l; }
                void Stored() { _field = new List<int>(); }
            }
            """));

    [Fact]
    public async Task NotInside_reports_a_chain_once() => Assert.Equal(
        ["s.Trim().Trim().Trim()"],
        await FindAsync(
            Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Requires("System.String")
                .Where(Call.To("Trim")).Where(When.NotInside(Call.To("Trim"))),
            "class C { string M(string s) => s.Trim().Trim().Trim(); }"));

    [Fact]
    public async Task NoParameterOfType_skips_methods_that_take_the_type() => Assert.Equal(
        ["new List<int>()"],
        await FindAsync(NewList().Where(When.NoParameterOfType("System.IServiceProvider")), """
            using System.Collections.Generic;
            class C
            {
                object A() => new List<int>();
                object B(System.IServiceProvider services) => new List<int>();
            }
            """));

    [Fact]
    public async Task To_needs_the_required_type_and_ToOrDerived_accepts_derived_types()
    {
        const string Source = """
            class Base { public void Go() { } }
            class Derived : Base { public new void Go() { } }
            class C { void M(Base b, Derived d) { b.Go(); d.Go(); } }
            """;
        var rule = Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Requires("Base");
        Assert.Equal(["b.Go()"], await FindAsync(rule.Where(Call.To("Go")), Source));
        Assert.Equal(["b.Go()", "d.Go()"], await FindAsync(Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Requires("Base").Where(Call.ToOrDerived("Go")), Source));
    }

    [Fact]
    public async Task WrittenOnAnInstance_and_MethodName_point_at_the_name() => Assert.Equal(
        ["Trim"],
        await FindAsync(
            Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Requires("System.String")
                .Where(Call.To("Trim")).Where(Call.WrittenOnAnInstance).At(Locations.MethodName),
            "class C { string M(string s) => s.Trim(); }"));

    [Fact]
    public async Task Creation_checks_and_CreationSpan()
    {
        const string Source = """
            class Old { [System.Obsolete] public Old() { } public Old(int a) { } }
            class C { object A = new Old(1) { }; object B = new Old(); object D = new object(); }
            """;
        var rule = Rule.On<IObjectCreationOperation>(Probe, OperationKind.ObjectCreation).Requires("Old")
            .Where(Creation.OfRequiredType).Where(Creation.ConstructorNotObsolete).At(Locations.CreationSpan);
        Assert.Equal(["new Old(1)"], await FindAsync(rule, Source));
    }

    [Fact]
    public async Task Mutated_means_assigned_or_changed_through_a_method() => Assert.Equal(
        ["l.Capacity", "b.Items", "b.Inner", "b.Inner.Items"],
        await FindAsync(
            Rule.On<IPropertyReferenceOperation>(Probe, OperationKind.PropertyReference).Requires("System.Object")
                .Where((p, _) => p.Property.Name is "Capacity" or "Items" or "Inner")
                .Where(When.Mutated("Clear")),
            """
            using System.Collections.Generic;
            class Box { public List<int> Items { get; } = new(); public Box Inner { get; set; } }
            class C
            {
                void M(List<int> l, Box b)
                {
                    l.Capacity = 5;
                    var c = l.Capacity;
                    b.Items.Clear();
                    var n = b.Items.Count;
                    b.Inner.Items.Clear();
                }
            }
            """));

    [Fact]
    public async Task InOrdinaryMethod_and_SameInstance() => Assert.Equal(
        ["_list.Count"],
        await FindAsync(
            Rule.On<IPropertyReferenceOperation>(Probe, OperationKind.PropertyReference).Requires("System.Collections.Generic.List`1")
                .Where((p, c) => p.Property.Name == "Capacity" || p.Property.Name == "Count")
                .Where(When.InOrdinaryMethod)
                .Where(SameInstance.AlsoCalls(m => m.Name == "Clear")),
            """
            using System.Collections.Generic;
            class C
            {
                List<int> _list = new();
                C() { var n = _list.Count; _list.Clear(); }
                void M() { var n = _list.Count; _list.Clear(); }
                void Own() { var l = new List<int>(); var n = l.Count; l.Clear(); }
            }
            """));

    private static CheckRule<IInvocationOperation> CallsTo(string name) =>
        Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Where(Call.Named(name));

    [Fact]
    public async Task NotInEntryPoint_and_NotInTopLevelStatements()
    {
        const string Program = """
            System.Console.WriteLine();
            void Local() => System.Console.WriteLine();
            class C { void M() => System.Console.WriteLine(); }
            """;
        var compilation = (await Analyze.CompileAsync(Program)).WithOptions(new Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions(OutputKind.ConsoleApplication));
        async Task<string[]> Run(TableRule rule) =>
            [.. (await compilation.WithAnalyzers([new TableRulesAnalyzer(rule)]).GetAnalyzerDiagnosticsAsync()).Select(d => d.Location.GetLineSpan().StartLinePosition.Line.ToString(System.Globalization.CultureInfo.InvariantCulture)).Order()];

        // Roslyn gives the enclosing member as the containing symbol of a local function, so both skip it.
        Assert.Equal(["2"], await Run(CallsTo("WriteLine").Where(When.NotInEntryPoint)));
        Assert.Equal(["2"], await Run(CallsTo("WriteLine").Where(When.NotInTopLevelStatements)));
    }

    [Fact]
    public async Task NotInLambda_NotInTypeEndingWith_and_InLoopUnconditionally()
    {
        const string Source = """
            class Service
            {
                void M(bool b)
                {
                    Go();
                    System.Action a = () => Go();
                    for (var i = 0; i < 2; i++) { Go(); if (b) Go(); try { Go(); } catch { } }
                }
                void Go() { }
            }
            class ServiceTests { void M() => Go(); void Go() { } }
            """;
        Assert.Equal(5, (await FindAsync(CallsTo("Go").Where(When.NotInLambda), Source)).Length);
        Assert.Equal(5, (await FindAsync(CallsTo("Go").Where(When.NotInTypeEndingWith("Tests")), Source)).Length);
        Assert.Single(await FindAsync(CallsTo("Go").Where(When.InLoopUnconditionally), Source));
    }

    [Fact]
    public async Task ToAnyOf_needs_one_of_the_types() => Assert.Equal(
        ["System.Console.WriteLine()", "System.Diagnostics.Debug.WriteLine(\"a\")"],
        await FindAsync(
            Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Where(Call.ToAnyOf(["System.Console", "System.Diagnostics.Debug", "No.Such.Type"], "WriteLine")),
            "class C { void M(System.IO.TextWriter w) { System.Console.WriteLine(); System.Diagnostics.Debug.WriteLine(\"a\"); w.WriteLine(); } }"));

    [Fact]
    public async Task NamedOnDerived_and_IsStatic() => Assert.Equal(
        ["Derived.Default"],
        await FindAsync(
            Rule.On<IPropertyReferenceOperation>(Probe, OperationKind.PropertyReference).Requires("Base")
                .Where(Property.NamedOnDerived("Default")).Where(Property.IsStatic),
            """
            class Base { }
            class Derived : Base { public static Derived Default => null; public Derived Other => null; }
            class Unrelated { public static Unrelated Default => null; }
            class C { object M(Derived d) => (Derived.Default, d.Other, Unrelated.Default); }
            """));

    [Fact]
    public async Task Method_checks()
    {
        const string Source = """
            using System.IO;
            using System.Threading.Tasks;
            public class Api
            {
                public Stream Direct() => null;
                public Task<Stream> Later() => null;
                public ValueTask<Stream> Value() => default;
                public int Other() => 0;
                internal Stream Hidden() => null;
                public void Take(Stream s) { }
                public Api() { }
            }
            class Internal { public Stream Open() => null; }
            """;
        var methods = () => Rule.OnSymbol<IMethodSymbol>(Probe, SymbolKind.Method);
        Assert.Equal(["Direct", "Later", "Value"], await FindAsync(methods().Where(Method.Returns("System.IO.Stream")).Where(Method.PublicApi), Source));
        Assert.Equal(["Direct", "Later", "Value", "Hidden", "Open"], await FindAsync(methods().Where(Method.Returns("System.IO.Stream", "No.Such.Type")), Source));
        Assert.Equal(["Take"], await FindAsync(methods().Requires("System.IO.Stream").Where(Method.TakesRequiredType), Source));
        Assert.Equal(6, (await FindAsync(methods().Where(Method.Ordinary).Where((m, _) => m.ContainingType.Name == "Api"), Source)).Length);
    }

    [Fact]
    public async Task Class_checks() => Assert.Equal(
        ["Both"],
        await FindAsync(
            Rule.OnSymbol<INamedTypeSymbol>(Probe, SymbolKind.NamedType).Requires("System.IO.Stream")
                .Where(Class.HasFieldOfRequiredType).Where(Class.HasFieldOfAnyType("System.IO.TextWriter", "No.Such.Type")),
            """
            class Both { System.IO.Stream s; System.IO.TextWriter w; }
            class One { System.IO.Stream s; }
            class Other { System.IO.TextWriter w; }
            """));

    [Fact]
    public async Task Ef_checks_find_contexts_and_stay_silent_without_EF()
    {
        const string Context = """
            namespace Microsoft.EntityFrameworkCore { public class DbContext { public int SaveChanges() => 0; } }
            class Shop : Microsoft.EntityFrameworkCore.DbContext { }
            class Fake { public int SaveChanges() => 0; }
            """;
        const string Use = "class C { void M(Shop s, Fake f) { s.SaveChanges(); f.SaveChanges(); var n = new Shop(); var g = new Fake(); } }";
        Assert.Equal(["s.SaveChanges()"], await FindAsync(CallsTo("SaveChanges").RequiresEntityFramework().Where(Ef.CalledOnContext), Context + Use));
        Assert.Equal(["new Shop()"], await FindAsync(
            Rule.On<IObjectCreationOperation>(Probe, OperationKind.ObjectCreation).RequiresEntityFramework().Where(Ef.CreatesContext), Context + Use));
        Assert.Empty(await FindAsync(CallsTo("SaveChanges").RequiresEntityFramework(), "class Fake { public int SaveChanges() => 0; void M() => SaveChanges(); }"));
    }

    [Fact]
    public async Task OnlyIf_keeps_the_rule_silent() => Assert.Empty(
        await FindAsync(CallsTo("M").OnlyIf(capabilities => capabilities.HasType("No.Such.Type")), "class C { void M() => M(); }"));

    [Fact]
    public async Task Requires_keeps_the_rule_silent_without_the_type() => Assert.Empty(
        await FindAsync(Rule.On<IInvocationOperation>(Probe, OperationKind.Invocation).Requires("No.Such.Type"), "class C { void M() => M(); }"));
}
