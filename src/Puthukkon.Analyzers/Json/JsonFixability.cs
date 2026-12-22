using System.Threading;
using Microsoft.CodeAnalysis;
using Puthukkon.Core;
using Puthukkon.Core.Json;

namespace Puthukkon.Analyzers.Json;

/// <summary>Shared answer to "why can this JSON call not be rewritten automatically?" for PTK001, PTK002 and PTK050.</summary>
internal static class JsonFixability
{
    /// <summary>Returns the reason as a message suffix, or an empty string when the fix is safe.</summary>
    public static string Blocker(JsonCall call, bool aggressive, SemanticModel model, CancellationToken ct)
    {
        if (call.HasUnsupportedArguments)
            return Suffix.NoFix("the serializer settings have no direct equivalent");
        if (!call.IsNewtonsoft)
            return Suffix.None;
        if (call.IsGuardedByNewtonsoftCatch(model, ct))
            return Suffix.NoFix("a Newtonsoft.Json exception is caught around it");

        return JsonPortability.Of(call.ModelType, forRead: !call.IsSerialize) switch
        {
            Portability.NotPortable => Suffix.NoFix($"'{call.ModelType.Name}' depends on Newtonsoft.Json"),
            Portability.NeedsReview when !aggressive => Suffix.NoFix($"System.Text.Json may treat '{call.ModelType.Name}' differently"),
            _ => Suffix.None,
        };
    }
}
