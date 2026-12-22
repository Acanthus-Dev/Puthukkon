using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Diagnostics;

namespace Puthukkon.Core;

/// <summary>How willing Puthukkon is to offer fixes that carry a behaviour note.</summary>
public enum PuthukkonMode
{
    /// <summary>Behaviour-note rules are hints only.</summary>
    Conservative,

    /// <summary>Default: only behaviour-preserving fixes.</summary>
    Standard,

    /// <summary>Behaviour-note fixes are offered too.</summary>
    Aggressive,
}

/// <summary>Style used by the PTK040 fix.</summary>
public enum MvvmStyle
{
    /// <summary><c>[ObservableProperty]</c> on the backing field.</summary>
    Field,

    /// <summary><c>[ObservableProperty]</c> on a partial property, when the project supports it.</summary>
    PartialProperty,
}

/// <summary>Which JSON library the project wants to end up with.</summary>
public enum JsonTarget
{
    /// <summary>Not configured: PTK050 reports but offers no fix.</summary>
    Unspecified,

    /// <summary>The project stays on Newtonsoft.Json: PTK050 is silent.</summary>
    KeepNewtonsoft,

    /// <summary>The project is moving to System.Text.Json: PTK050 offers its fix.</summary>
    SystemTextJson,
}

/// <summary>Typed view of the <c>puthukkon.*</c> keys in <c>.editorconfig</c> / <c>.globalconfig</c>.</summary>
public sealed class PuthukkonOptions
{
    public const string ModeKey = "puthukkon.mode";
    public const string MvvmStyleKey = "puthukkon.mvvm.style";
    public const string JsonTargetKey = "puthukkon.json.target";
    public const string PreferFactoryKey = "puthukkon.http.prefer_factory";

    private readonly AnalyzerConfigOptions _tree;
    private readonly AnalyzerConfigOptions _global;

    private PuthukkonOptions(AnalyzerConfigOptions tree, AnalyzerConfigOptions global)
    {
        _tree = tree;
        _global = global;
    }

    /// <summary>The active mode; <see cref="PuthukkonMode.Standard"/> when unset or invalid.</summary>
    public PuthukkonMode Mode => Get(ModeKey) switch
    {
        "conservative" => PuthukkonMode.Conservative,
        "aggressive" => PuthukkonMode.Aggressive,
        _ => PuthukkonMode.Standard,
    };

    /// <summary>The preferred <c>[ObservableProperty]</c> style.</summary>
    public MvvmStyle MvvmStyle => Get(MvvmStyleKey) == "partial_property" ? MvvmStyle.PartialProperty : MvvmStyle.Field;

    /// <summary>The configured JSON target.</summary>
    public JsonTarget JsonTarget => Get(JsonTargetKey) switch
    {
        "system_text_json" => JsonTarget.SystemTextJson,
        "keep_newtonsoft" => JsonTarget.KeepNewtonsoft,
        _ => JsonTarget.Unspecified,
    };

    /// <summary>Whether PTK003 recommends <c>IHttpClientFactory</c> (default) or a shared static client.</summary>
    public bool PreferHttpClientFactory => Get(PreferFactoryKey) != "false";

    /// <summary>True in aggressive mode.</summary>
    public bool IsAggressive => Mode == PuthukkonMode.Aggressive;

    /// <summary>Reads the options that apply to <paramref name="tree"/>.</summary>
    public static PuthukkonOptions For(AnalyzerOptions options, SyntaxTree tree)
    {
        var provider = options.AnalyzerConfigOptionsProvider;
        return new PuthukkonOptions(provider.GetOptions(tree), provider.GlobalOptions);
    }

    private string? Get(string key)
    {
        if (!_tree.TryGetValue(key, out var value) && !_global.TryGetValue(key, out value))
            return null;

        return value.Trim().ToLowerInvariant();
    }
}
