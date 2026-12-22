using System.Threading.Tasks;
using Microsoft.CodeAnalysis.CSharp;
using Puthukkon.Analyzers.Language;
using Puthukkon.CodeFixes.Language;

namespace Puthukkon.Analyzers.Tests.Language;

public class PTK090Tests : RuleTests<PTK090_DtoToRecordAnalyzer, PTK090_DtoToRecordCodeFix>
{
    protected override string Positive => """
        /// <summary>A port.</summary>
        public class {|PTK090:PortDto|}
        {
            public PortDto(string code, string? name) { Code = code; this.Name = name; }
            public string? Name { get; }
            public string Code { get; init; }
        }

        public sealed class {|PTK090:Box|}<T> where T : class
        {
            public Box(T value) => Value = value;
            public T Value { get; }
        }
        """;

    [Fact]
    public Task Aggressive_mode_converts() => Fix(
        Positive,
        """
        /// <summary>A port.</summary>
        public record PortDto(string Code, string? Name);

        public sealed record Box<T>(T Value) where T : class;
        """,
        Aggressive);

    private const string WithEquality = """
        using System;
        public sealed class {|PTK090:Point|} : IEquatable<Point>
        {
            public Point(int x, int y) { X = x; Y = y; }
            public int X { get; }
            public int Y { get; }
            public bool Equals(Point? other) => other is not null && X == other.X && Y == other.Y;
            public override bool Equals(object? obj) => Equals(obj as Point);
            public override int GetHashCode() => HashCode.Combine(X, Y);
        }
        """;

    [Fact]
    public Task Value_equality_is_fixed_in_standard_mode() => Fix(WithEquality, "using System;\npublic sealed record Point(int X, int Y);");

    [Fact]
    public Task Reference_equality_is_a_hint_in_standard_mode() => Check(Positive);

    [Fact]
    public Task Conservative_mode_only_hints() => Check(WithEquality, Conservative);

    [Theory]
    [InlineData("class User { object M() => new Point(x: 1, y: 2); }")]
    [InlineData("class User { Point M() => new(x: 1, y: 2); }")]
    public Task Named_arguments_block_the_fix(string user) => Check(WithEquality, new() { Extra = [user] });

    [Fact]
    public Task Comments_and_attributes_block_the_fix() => Check(
        """
        public class {|PTK090:A|} { public A(int x) { X = x; } /* why */ public int X { get; } }
        public class {|PTK090:B|} { public B(int x = 1) { X = x; } public int X { get; } }
        """,
        Aggressive);

    [Fact]
    public Task Ignores_other_classes() => Check("""
        public class Mutable { public Mutable(int x) { X = x; } public int X { get; set; } }
        public class Logic { public Logic(int x) { X = x + 1; } public int X { get; } }
        public class Method { public Method(int x) { X = x; } public int X { get; } public int Twice() => X * 2; }
        public class Derived : Mutable { public Derived(int y) : base(y) { Y = y; } public int Y { get; } }
        public class Renamed { public Renamed(int y) { X = y; } public int X { get; } }
        public class NoConstructor { public int X { get; init; } }
        public class Converted { public Converted(int x) { X = x; } public long X { get; } }
        public abstract class Abstract { public Abstract(int x) { X = x; } public int X { get; } }
        """);

    [Fact]
    public Task Silent_without_records() => Check(
        "public class A { public A(int x) { X = x; } public int X { get; } }", new() { Target = Target.Net472 });

    [Fact]
    public Task Silent_without_IsExternalInit() => Check(
        "public class A { public A(int x) { X = x; } public int X { get; } }", new() { Target = Target.Net472, Language = LanguageVersion.CSharp9 });
}

public class PTK091Tests : HintTests<PTK091_SystemClockAnalyzer>
{
    protected override string Positive => """
        using System;
        interface IClock { }
        interface ICache { }
        class A : ICache { bool Old(DateTime d) => d < {|PTK091:DateTime.UtcNow|}.AddMinutes(-5); }
        class B { public B(ICache cache) { } DateTimeOffset T => {|PTK091:DateTimeOffset.Now|}; DateTime D() => {|PTK091:DateTime.Today|}; }
        """;

    [Fact]
    public Task Ignores_static_and_data_classes() => Check("""
        using System;
        using System.Collections.Generic;
        interface ICache { }
        class Dto { public DateTime Created { get; } = DateTime.UtcNow; public Dto(List<int> x, IEnumerable<int> y) { } }
        class S : ICache { static DateTime Now() => DateTime.UtcNow; DateTime Max => DateTime.MaxValue; }
        class Clock : TimeProvider, ICache { public override DateTimeOffset GetUtcNow() => DateTimeOffset.UtcNow; }
        record R(ICache C) { DateTime N => DateTime.Now; }
        class D : IDisposable { DateTime N => DateTime.Now; public void Dispose() { } }
        """);

    [Fact]
    public Task Silent_without_TimeProvider() => Check(
        "interface I { } class A : I { System.DateTime N => System.DateTime.Now; }", Target.Net472);
}
