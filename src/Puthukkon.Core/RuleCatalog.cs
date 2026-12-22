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
        new("PTK009", Categories.Http, "Changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage", RuleSeverity.Suggestion, FixKind.Hint, ".NET Framework or .NET"),
        new("PTK010", Categories.Async, "Sync-over-async .Result / .Wait() / GetAwaiter().GetResult() → await", RuleSeverity.Warning, FixKind.BehaviourNote, "–"),
        new("PTK011", Categories.Async, "async void method → async Task", RuleSeverity.Warning, FixKind.Automatic, "–"),
        new("PTK012", Categories.Async, "Thread.Sleep in async method → await Task.Delay", RuleSeverity.Warning, FixKind.Automatic, "–"),
        new("PTK013", Categories.Async, "Task.Factory.StartNew → Task.Run", RuleSeverity.Suggestion, FixKind.Automatic, "–"),
        new("PTK014", Categories.Async, "Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny", RuleSeverity.Suggestion, FixKind.Automatic, ".NET Framework or .NET"),
        new("PTK015", Categories.Async, "ContinueWith chains → await", RuleSeverity.Suggestion, FixKind.Hint, ".NET Framework or .NET"),
        new("PTK017", Categories.Async, "Synchronous I/O in async methods → async overload", RuleSeverity.Suggestion, FixKind.Automatic, "An async overload in the target framework"),
        new("PTK018", Categories.Async, "Polling loop with Task.Delay → PeriodicTimer", RuleSeverity.Info, FixKind.Hint, ".NET 6+"),
        new("PTK020", Categories.Guards, "Manual null guard → ArgumentNullException.ThrowIfNull", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentNullException.ThrowIfNull (.NET 6+)"),
        new("PTK021", Categories.Guards, "Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentException.ThrowIfNullOrEmpty (.NET 7+) / ThrowIfNullOrWhiteSpace (.NET 8+)"),
        new("PTK022", Categories.Guards, "Manual range guard → ArgumentOutOfRangeException helpers", RuleSeverity.Suggestion, FixKind.Automatic, "ArgumentOutOfRangeException.ThrowIf... (.NET 8+)"),
        new("PTK023", Categories.Guards, "Custom Guard.NotNull helpers → built-in throw helpers", RuleSeverity.Suggestion, FixKind.Automatic, ".NET 6+ (ThrowIfNull), .NET 7+ (ThrowIfNullOrEmpty), .NET 8+ (ThrowIfNullOrWhiteSpace)"),
        new("PTK030", Categories.Config, "ConfigurationManager.AppSettings → Options pattern", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK031", Categories.Config, "ConfigurationManager.ConnectionStrings → GetConnectionString", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK033", Categories.Config, "Hard-coded connection strings and secrets → configuration / Key Vault", RuleSeverity.Suggestion, FixKind.Hint, "Any"),
        new("PTK040", Categories.Mvvm, "INotifyPropertyChanged boilerplate → [ObservableProperty]", RuleSeverity.Suggestion, FixKind.Automatic, "CommunityToolkit.Mvvm 8+"),
        new("PTK041", Categories.Mvvm, "Hand-written command property → [RelayCommand]", RuleSeverity.Suggestion, FixKind.Automatic, "CommunityToolkit.Mvvm 8+"),
        new("PTK042", Categories.Mvvm, "Custom ViewModelBase → ObservableObject", RuleSeverity.Info, FixKind.Hint, "CommunityToolkit.Mvvm (suggested package)"),
        new("PTK050", Categories.Json, "Newtonsoft.Json JsonConvert → System.Text.Json", RuleSeverity.Info, FixKind.BehaviourNote, "System.Text.Json (built in on .NET Core 3+, NuGet on .NET Framework)"),
        new("PTK060", Categories.Data, "ADO.NET reader mapping loop → Dapper / EF Core", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK061", Categories.Data, "Concatenated SQL → parameterized query", RuleSeverity.Warning, FixKind.Hint, "–"),
        new("PTK070", Categories.Logging, "Console / Debug / Trace output → ILogger", RuleSeverity.Suggestion, FixKind.Hint, "Microsoft.Extensions.Logging"),
        new("PTK071", Categories.Logging, "Interpolated log message → structured message template", RuleSeverity.Suggestion, FixKind.Automatic, "Microsoft.Extensions.Logging"),
        new("PTK080", Categories.Concurrency, "lock + Dictionary cache → ConcurrentDictionary / IMemoryCache", RuleSeverity.Info, FixKind.Hint, "–"),
        new("PTK081", Categories.Concurrency, "BackgroundWorker → async/await and IProgress", RuleSeverity.Suggestion, FixKind.Hint, ".NET Framework 4.5+ or .NET"),
        new("PTK082", Categories.Concurrency, "new Thread / ThreadPool.QueueUserWorkItem → Task.Run", RuleSeverity.Suggestion, FixKind.BehaviourNote, ".NET Framework 4.5+ or .NET"),
        new("PTK083", Categories.Concurrency, "Timer in a service → BackgroundService + PeriodicTimer", RuleSeverity.Info, FixKind.Hint, ".NET 6+ with Microsoft.Extensions.Hosting"),
        new("PTK086", Categories.Concurrency, "Lock around async work → SemaphoreSlim.WaitAsync", RuleSeverity.Suggestion, FixKind.Hint, ".NET Framework 4.5+ or .NET"),
        new("PTK090", Categories.Language, "Immutable DTO class → record", RuleSeverity.Info, FixKind.BehaviourNote, "C# 9 and IsExternalInit (.NET 5+)"),
        new("PTK091", Categories.Language, "DateTime.Now in services → TimeProvider", RuleSeverity.Info, FixKind.Hint, "System.TimeProvider (.NET 8+, or Microsoft.Bcl.TimeProvider)"),
        new("PTK100", Categories.Web, "HttpContext.Current → injected HttpContext / IHttpContextAccessor", RuleSeverity.Suggestion, FixKind.Hint, "System.Web"),
        new("PTK103", Categories.Web, "Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x)", RuleSeverity.Suggestion, FixKind.BehaviourNote, "ASP.NET Web API 2"),
        new("PTK104", Categories.Web, "Manual ModelState check → automatic validation by [ApiController]", RuleSeverity.Suggestion, FixKind.Automatic, "ASP.NET Core 2.1+"),
        new("PTK107", Categories.Web, "try/catch in every action → IExceptionHandler + ProblemDetails", RuleSeverity.Suggestion, FixKind.Hint, "ASP.NET Core 8+"),
        new("PTK113", Categories.Web, "Manual JWT validation → AddAuthentication().AddJwtBearer()", RuleSeverity.Suggestion, FixKind.Hint, "ASP.NET Core"),
        new("PTK115", Categories.Web, "Hand-written health check controller → MapHealthChecks", RuleSeverity.Info, FixKind.Hint, "ASP.NET Core"),
        new("PTK130", Categories.DependencyInjection, "Unity container → Microsoft.Extensions.DependencyInjection", RuleSeverity.Info, FixKind.Hint, "Any"),
        new("PTK131", Categories.DependencyInjection, "Autofac with basic registrations → Microsoft.Extensions.DependencyInjection", RuleSeverity.Info, FixKind.Hint, "Any"),
        new("PTK132", Categories.DependencyInjection, "Ninject bindings → Microsoft.Extensions.DependencyInjection", RuleSeverity.Info, FixKind.Hint, "Any"),
        new("PTK133", Categories.DependencyInjection, "Service locator → constructor injection", RuleSeverity.Suggestion, FixKind.Hint, "A DI container"),
        new("PTK134", Categories.DependencyInjection, "Static singleton Instance property → DI singleton registration", RuleSeverity.Info, FixKind.Hint, "Microsoft.Extensions.DependencyInjection"),
        new("PTK135", Categories.DependencyInjection, "(T)provider.GetService(typeof(T)) → GetService<T>() / GetRequiredService<T>()", RuleSeverity.Suggestion, FixKind.Automatic, "Microsoft.Extensions.DependencyInjection.Abstractions"),
        new("PTK140", Categories.Caching, "System.Runtime.Caching.MemoryCache → IMemoryCache", RuleSeverity.Suggestion, FixKind.Hint, ".NET Framework 4.7.2+ or .NET"),
        new("PTK141", Categories.Caching, "HttpRuntime.Cache / HttpContext.Cache → IMemoryCache", RuleSeverity.Suggestion, FixKind.Hint, "System.Web"),
        new("PTK142", Categories.Caching, "Hand-made memory + Redis cache → HybridCache", RuleSeverity.Info, FixKind.Hint, "Microsoft.Extensions.Caching.Hybrid"),
        new("PTK143", Categories.Caching, "ConnectionMultiplexer.Connect per call → shared multiplexer", RuleSeverity.Suggestion, FixKind.Hint, "StackExchange.Redis"),
        new("PTK144", Categories.Caching, "Synchronous Redis calls in async methods → async overloads", RuleSeverity.Suggestion, FixKind.Automatic, "StackExchange.Redis"),
        new("PTK145", Categories.Caching, "Check-then-set cache code → GetOrCreateAsync / HybridCache", RuleSeverity.Info, FixKind.Hint, "Microsoft.Extensions.Caching.Abstractions"),
        new("PTK243", Categories.Security, "Certificate file with a password in code → Key Vault / managed identity", RuleSeverity.Suggestion, FixKind.Hint, "Any"),
        new("PTK244", Categories.Security, "ClientSecretCredential / ClientCertificateCredential → ManagedIdentityCredential", RuleSeverity.Suggestion, FixKind.Hint, "Azure.Identity"),
        new("PTK300", Categories.Exceptions, "Empty catch-all blocks → log, handle or rethrow", RuleSeverity.Suggestion, FixKind.Hint, "Any"),
        new("PTK301", Categories.Exceptions, "logger.LogError(ex.Message) → logger.LogError(ex, \"message\")", RuleSeverity.Suggestion, FixKind.Automatic, "Microsoft.Extensions.Logging"),
        new("PTK303", Categories.Exceptions, "Parse in try/catch → TryParse", RuleSeverity.Suggestion, FixKind.Automatic, ".NET Framework or .NET"));

    private static readonly ImmutableDictionary<string, RuleMetadata> ById = All.ToImmutableDictionary(r => r.Id);

    /// <summary>Finds a rule by ID, or returns null.</summary>
    public static RuleMetadata? Find(string id) => ById.TryGetValue(id, out var rule) ? rule : null;
}
