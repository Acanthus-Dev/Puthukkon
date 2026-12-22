using System.Collections.Immutable;

namespace Puthukkon.Core;

/// <summary>All rules, ordered by ID.</summary>
public static class RuleCatalog
{
    /// <summary>Every rule Puthukkon ships.</summary>
    public static readonly ImmutableArray<RuleMetadata> All = ImmutableArray.Create<RuleMetadata>(
        new("PTK001", Categories.Http, "Manual JSON read and deserialize → GetFromJsonAsync / ReadFromJsonAsync", RuleSeverity.Warning, FixKind.Automatic, "System.Net.Http.Json (built in on .NET 5+, NuGet on .NET Framework)"),
        new("PTK002", Categories.Http, "Manual JSON serialize + StringContent → PostAsJsonAsync / PutAsJsonAsync", RuleSeverity.Warning, FixKind.Automatic, "System.Net.Http.Json (built in on .NET 5+, NuGet on .NET Framework)"),
        new("PTK003", Categories.Http, "new HttpClient() per call → IHttpClientFactory or a shared client", RuleSeverity.Warning, FixKind.Hint, "System.Net.Http"),
        new("PTK004", Categories.Http, "WebClient / HttpWebRequest → HttpClient", RuleSeverity.Warning, FixKind.Hint, "A framework where these types are not marked obsolete"),
        new("PTK005", Categories.Http, "Hand-written HTTP retry loop → resilience handler", RuleSeverity.Info, FixKind.Hint, "Microsoft.Extensions.Http.Resilience (suggested package)"),
        new("PTK010", Categories.Async, "Sync-over-async .Result / .Wait() / GetAwaiter().GetResult() → await", RuleSeverity.Warning, FixKind.BehaviourNote, "–"),
        new("PTK011", Categories.Async, "async void method → async Task", RuleSeverity.Warning, FixKind.Automatic, "–"),
        new("PTK012", Categories.Async, "Thread.Sleep in async method → await Task.Delay", RuleSeverity.Warning, FixKind.Automatic, "–"),
        new("PTK013", Categories.Async, "Task.Factory.StartNew → Task.Run", RuleSeverity.Suggestion, FixKind.Automatic, "–"),
        new("PTK020", Categories.Guards, "Manual null guard → ArgumentNullException.ThrowIfNull", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentNullException.ThrowIfNull (.NET 6+)"),
        new("PTK021", Categories.Guards, "Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentException.ThrowIfNullOrEmpty (.NET 7+) / ThrowIfNullOrWhiteSpace (.NET 8+)"),
        new("PTK022", Categories.Guards, "Manual range guard → ArgumentOutOfRangeException helpers", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentOutOfRangeException.ThrowIf... (.NET 8+)"),
        new("PTK030", Categories.Config, "ConfigurationManager.AppSettings → Options pattern", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK031", Categories.Config, "ConfigurationManager.ConnectionStrings → GetConnectionString", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK040", Categories.Mvvm, "INotifyPropertyChanged boilerplate → [ObservableProperty]", RuleSeverity.Suggestion, FixKind.Automatic, "CommunityToolkit.Mvvm 8+"),
        new("PTK041", Categories.Mvvm, "Hand-written command property → [RelayCommand]", RuleSeverity.Suggestion, FixKind.Automatic, "CommunityToolkit.Mvvm 8+"),
        new("PTK042", Categories.Mvvm, "Custom ViewModelBase → ObservableObject", RuleSeverity.Info, FixKind.Hint, "CommunityToolkit.Mvvm (suggested package)"),
        new("PTK050", Categories.Json, "Newtonsoft.Json JsonConvert → System.Text.Json", RuleSeverity.Info, FixKind.BehaviourNote, "System.Text.Json (built in on .NET Core 3+, NuGet on .NET Framework)"),
        new("PTK060", Categories.Data, "ADO.NET reader mapping loop → Dapper / EF Core", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK061", Categories.Data, "Concatenated SQL → parameterized query", RuleSeverity.Warning, FixKind.Hint, "–"),
        new("PTK070", Categories.Logging, "Console / Debug / Trace output → ILogger", RuleSeverity.Suggestion, FixKind.Hint, "Microsoft.Extensions.Logging"),
        new("PTK071", Categories.Logging, "Interpolated log message → structured message template", RuleSeverity.Suggestion, FixKind.Automatic, "Microsoft.Extensions.Logging"),
        new("PTK080", Categories.Concurrency, "lock + Dictionary cache → ConcurrentDictionary / IMemoryCache", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK090", Categories.Language, "Immutable DTO class → record", RuleSeverity.Info, FixKind.BehaviourNote, "C# 9 and IsExternalInit (.NET 5+)"),
        new("PTK091", Categories.Language, "DateTime.Now in services → TimeProvider", RuleSeverity.Info, FixKind.Hint, "System.TimeProvider (.NET 8+, or Microsoft.Bcl.TimeProvider)"));

    private static readonly ImmutableDictionary<string, RuleMetadata> ById = All.ToImmutableDictionary(r => r.Id);

    /// <summary>Finds a rule by ID, or returns null.</summary>
    public static RuleMetadata? Find(string id) => ById.TryGetValue(id, out var rule) ? rule : null;
}
