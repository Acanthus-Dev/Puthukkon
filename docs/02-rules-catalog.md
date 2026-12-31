# 02 — Rules Catalog

Rule ID prefix: **PTK** (Puthukkon). IDs are permanent.

**Legend**
- **Fix**: ✅ automatic code fix · 💡 info/hint only · ⚙️ fix behind option or with behaviour note
- **Sev**: default severity in `standard` mode (W = warning, S = suggestion, I = info)
- **MVP**: included in milestone M1
- **Status**: 📐 planned · 🚧 in progress · ✅ done · ⛔ dropped

> Before implementing any rule, verify it isn't already covered by a built-in `IDE`/`CA`/`SYSLIB` rule on the target SDK. If it is, mark ⛔ and note which rule covers it.

This page holds the specs. The machine-readable list, with each rule's **tier** and **where its code lives** (`rules.json`, `CheckRules.cs` or its own class), is [`src/Puthukkon.Core/rules.json`](../src/Puthukkon.Core/rules.json); see [11-rule-table.md](11-rule-table.md).

## Summary

| ID | Category | Title | Fix | Sev | MVP | Status |
|---|---|---|---|---|---|---|
| PTK001 | HTTP | Manual JSON read/deserialize → `GetFromJsonAsync` / `ReadFromJsonAsync` | ✅ | W | ✅ | ✅ |
| PTK002 | HTTP | Manual JSON serialize + `StringContent` → `PostAsJsonAsync` / `PutAsJsonAsync` | ✅ | W | ✅ | ✅ |
| PTK003 | HTTP | `new HttpClient()` per call → `IHttpClientFactory` / shared client | 💡 | W | ✅ | ✅ |
| PTK004 | HTTP | `WebClient` / `HttpWebRequest` → `HttpClient` | 💡 | W | | ✅ |
| PTK005 | HTTP | Hand-written retry loop around HTTP → resilience handler | 💡 | I | | ✅ |
| PTK010 | Async | Sync-over-async `.Result` / `.Wait()` / `GetAwaiter().GetResult()` → `await` | ⚙️ | W | ✅ | ✅ |
| PTK011 | Async | `async void` method (non event handler) → `async Task` | ✅ | W | ✅ | ✅ |
| PTK012 | Async | `Thread.Sleep` inside async method → `await Task.Delay` | ✅ | W | | ✅ |
| PTK013 | Async | `Task.Factory.StartNew` without options → `Task.Run` | ✅ | S | | ✅ |
| PTK020 | Guards | Manual null guard → `ArgumentNullException.ThrowIfNull` | ✅ | S | ✅ | ✅ |
| PTK021 | Guards | Manual null/empty string guard → `ThrowIfNullOrEmpty` / `ThrowIfNullOrWhiteSpace` | ✅ | S | ✅ | ✅ |
| PTK022 | Guards | Manual range guard → `ArgumentOutOfRangeException.ThrowIfNegative` etc. | ✅ | S | | ✅ |
| PTK030 | Config | `ConfigurationManager.AppSettings[...]` → Options pattern | 💡 | I | ✅ | ✅ |
| PTK031 | Config | `ConfigurationManager.ConnectionStrings[...]` → `IConfiguration.GetConnectionString` | 💡 | I | | ✅ |
| PTK040 | WPF/MVVM | `INotifyPropertyChanged` boilerplate property → `[ObservableProperty]` | ✅ | S | ✅ | ✅ |
| PTK041 | WPF/MVVM | Hand-written `ICommand`/`RelayCommand` field+property → `[RelayCommand]` | ✅ | S | ✅ | ✅ |
| PTK042 | WPF/MVVM | Custom `ViewModelBase` with `SetProperty`/`OnPropertyChanged` → `ObservableObject` | 💡 | I | | ✅ |
| PTK050 | JSON | `JsonConvert.SerializeObject/DeserializeObject` → `System.Text.Json` | ⚙️ | I | | ✅ |
| PTK060 | Data | ADO.NET `SqlDataReader` mapping loop → Dapper / EF Core | 💡 | I | | ✅ |
| PTK061 | Data | String-concatenated SQL command text → parameterized query | 💡 | W | | ✅ |
| PTK070 | Logging | `Console.WriteLine` / `Debug.WriteLine` / `Trace` in library or web code → `ILogger` | 💡 | S | | ✅ |
| PTK071 | Logging | Interpolated/concatenated log message → structured message template | ✅ | S | | ✅ |
| PTK080 | Concurrency | `lock` + `Dictionary` used as cache → `ConcurrentDictionary` / `IMemoryCache` | 💡 | I | | ✅ |
| PTK090 | Language | Immutable DTO class (get-only/init props + ctor + equality) → `record` | ⚙️ | I | | ✅ |
| PTK091 | Language | `DateTime.Now`/`UtcNow` in testable service code → `TimeProvider` | 💡 | I | | ✅ |

### Added with batches 4–7

<!-- post-1.0 -->
| ID | Category | Title | Fix | Sev | MVP | Status |
|---|---|---|---|---|---|---|
| PTK006 | HTTP | ServicePointManager settings → SocketsHttpHandler / OS defaults | 💡 | I | | ✅ |
| PTK007 | HTTP | Query strings built by concatenation → escaped query strings | 💡 | I | | ✅ |
| PTK008 | HTTP | Authorization header as a string → AuthenticationHeaderValue | ✅ | I | | ✅ |
| PTK009 | HTTP | Changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage | 💡 | S | | ✅ |
| PTK014 | Async | Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny | ✅ | S | | ✅ |
| PTK015 | Async | ContinueWith chains → await | 💡 | S | | ✅ |
| PTK016 | Async | BeginX / EndX → built-in async methods | 💡 | I | | ✅ |
| PTK017 | Async | Synchronous I/O in async methods → async overload | ✅ | S | | ✅ |
| PTK018 | Async | Polling loop with Task.Delay → PeriodicTimer | 💡 | I | | ✅ |
| PTK019 | Async | Paged results collected in a list → IAsyncEnumerable<T> | 💡 | I | | ✅ |
| PTK023 | Guards | Custom Guard.NotNull helpers → built-in throw helpers | ✅ | S | | ✅ |
| PTK024 | Guards | Code Contracts → built-in throw helpers | ⚙️ | S | | ✅ |
| PTK032 | Config | Environment.GetEnvironmentVariable → IConfiguration | 💡 | I | | ✅ |
| PTK033 | Config | Hard-coded connection strings and secrets → configuration / Key Vault | 💡 | S | | ✅ |
| PTK034 | Config | Custom ConfigurationSection → options binding | 💡 | I | | ✅ |
| PTK035 | Config | Properties.Settings.Default → options / user settings service | 💡 | I | | ✅ |
| PTK043 | WPF/MVVM | Dispatcher.Invoke(new Action(...)) → await Dispatcher.InvokeAsync(...) | ✅ | S | | ✅ |
| PTK044 | WPF/MVVM | Click handler that calls the view model → command binding | 💡 | I | | ✅ |
| PTK045 | WPF/MVVM | Custom bool to Visibility converter → BooleanToVisibilityConverter | 💡 | I | | ✅ |
| PTK046 | WPF/MVVM | Hand-written INotifyDataErrorInfo → ObservableValidator | 💡 | I | | ✅ |
| PTK047 | WPF/MVVM | Custom messenger / event aggregator → WeakReferenceMessenger | 💡 | I | | ✅ |
| PTK051 | JSON | JObject.Parse with fixed property names → typed model | 💡 | I | | ✅ |
| PTK052 | JSON | JavaScriptSerializer / DataContractJsonSerializer → System.Text.Json | ⚙️ | S | | ✅ |
| PTK053 | JSON | Reflection-based System.Text.Json in loops → source-generated context | 💡 | I | | ✅ |
| PTK054 | Performance | new XmlSerializer(type, extraTypes) per call → cached instance | 💡 | S | | ✅ |
| PTK062 | Data | System.Data.SqlClient → Microsoft.Data.SqlClient | ⚙️ | I | | ✅ |
| PTK063 | Data | Synchronous ADO.NET calls in async methods → async overloads | ✅ | S | | ✅ |
| PTK064 | Data | DataSet / DataTable as return type → typed models | 💡 | I | | ✅ |
| PTK065 | Data | Parameters.AddWithValue → typed parameters | 💡 | I | | ✅ |
| PTK066 | Data | Manual rollback in catch → using for transactions | 💡 | I | | ✅ |
| PTK072 | Logging | log4net → ILogger<T> | 💡 | I | | ✅ |
| PTK073 | Logging | NLog loggers → ILogger<T> | 💡 | I | | ✅ |
| PTK074 | Logging | Static Serilog Log in libraries → ILogger<T> | 💡 | I | | ✅ |
| PTK075 | Logging | Logging in loops → [LoggerMessage] methods | 💡 | I | | ✅ |
| PTK081 | Concurrency | BackgroundWorker → async/await and IProgress | 💡 | S | | ✅ |
| PTK082 | Concurrency | new Thread / ThreadPool.QueueUserWorkItem → Task.Run | ⚙️ | S | | ✅ |
| PTK083 | Concurrency | Timer in a service → BackgroundService + PeriodicTimer | 💡 | I | | ✅ |
| PTK085 | Concurrency | ManualResetEvent / AutoResetEvent in async code → SemaphoreSlim / TaskCompletionSource | 💡 | I | | ✅ |
| PTK086 | Concurrency | Lock around async work → SemaphoreSlim.WaitAsync | 💡 | S | | ✅ |
| PTK087 | Concurrency | BlockingCollection → Channel<T> | 💡 | I | | ✅ |
| PTK092 | Language | Tuple<T1, T2> → value tuples | ✅ | I | | ✅ |
| PTK093 | Language | string.Format → interpolated string | ✅ | I | | ✅ |
| PTK094 | Language | Full dispose pattern without unmanaged resources → simple Dispose | 💡 | I | | ✅ |
| PTK095 | Language | ICloneable on data classes → record with with-expressions | 💡 | I | | ✅ |
| PTK096 | Language | DateTime for pure dates → DateOnly | 💡 | I | | ✅ |
| PTK097 | Performance | Stopwatch object for one measurement → GetTimestamp / GetElapsedTime | ✅ | I | | ✅ |
| PTK098 | Performance | new Random() → Random.Shared | ✅ | I | | ✅ |
| PTK099 | Data | Guid.NewGuid() for database keys → Guid.CreateVersion7() | 💡 | I | | ✅ |
| PTK100 | Web | HttpContext.Current → injected HttpContext / IHttpContextAccessor | 💡 | S | | ✅ |
| PTK101 | Web | Web API 2 ApiController → ControllerBase with [ApiController] | 💡 | I | | ✅ |
| PTK102 | Web | IHttpActionResult / HttpResponseMessage returns → IActionResult / ActionResult<T> | 💡 | I | | ✅ |
| PTK103 | Web | Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x) | ⚙️ | S | | ✅ |
| PTK104 | Web | Manual ModelState check → automatic validation by [ApiController] | ✅ | S | | ✅ |
| PTK105 | Web | Global.asax setup → Program.cs | 💡 | I | | ✅ |
| PTK106 | Web | [RoutePrefix] → [Route] on the controller | 💡 | I | | ✅ |
| PTK107 | Web | try/catch in every action → IExceptionHandler + ProblemDetails | 💡 | S | | ✅ |
| PTK108 | Web | Manual CORS headers → CORS middleware | 💡 | I | | ✅ |
| PTK109 | Web | Simple controllers → Minimal APIs | 💡 | I (off) | | ✅ |
| PTK110 | Web | Session["key"] → ASP.NET Core session / distributed cache | 💡 | I | | ✅ |
| PTK111 | Web | Server.MapPath / HostingEnvironment.MapPath → IWebHostEnvironment | 💡 | I | | ✅ |
| PTK112 | Web | OWIN Startup → ASP.NET Core middleware | 💡 | I | | ✅ |
| PTK113 | Web | Manual JWT validation → AddAuthentication().AddJwtBearer() | 💡 | S | | ✅ |
| PTK114 | Web | Swashbuckle on .NET 9+ → built-in OpenAPI | 💡 | I | | ✅ |
| PTK115 | Web | Hand-written health check controller → MapHealthChecks | 💡 | I | | ✅ |
| PTK116 | Web | Hand-written throttling → AddRateLimiter | 💡 | I | | ✅ |
| PTK130 | DependencyInjection | Unity container → Microsoft.Extensions.DependencyInjection | 💡 | I | | ✅ |
| PTK131 | DependencyInjection | Autofac with basic registrations → Microsoft.Extensions.DependencyInjection | 💡 | I | | ✅ |
| PTK132 | DependencyInjection | Ninject bindings → Microsoft.Extensions.DependencyInjection | 💡 | I | | ✅ |
| PTK133 | DependencyInjection | Service locator → constructor injection | 💡 | S | | ✅ |
| PTK134 | DependencyInjection | Static singleton Instance property → DI singleton registration | 💡 | I | | ✅ |
| PTK135 | DependencyInjection | (T)provider.GetService(typeof(T)) → GetService<T>() / GetRequiredService<T>() | ✅ | S | | ✅ |
| PTK140 | Caching | System.Runtime.Caching.MemoryCache → IMemoryCache | 💡 | S | | ✅ |
| PTK141 | Caching | HttpRuntime.Cache / HttpContext.Cache → IMemoryCache | 💡 | S | | ✅ |
| PTK142 | Caching | Hand-made memory + Redis cache → HybridCache | 💡 | I | | ✅ |
| PTK143 | Caching | ConnectionMultiplexer.Connect per call → shared multiplexer | 💡 | S | | ✅ |
| PTK144 | Caching | Synchronous Redis calls in async methods → async overloads | ✅ | S | | ✅ |
| PTK145 | Caching | Check-then-set cache code → GetOrCreateAsync / HybridCache | 💡 | I | | ✅ |
| PTK150 | Data | Entity Framework 6 context → EF Core migration marker | 💡 | I | | ✅ |
| PTK151 | Data | EF6 Database.SqlQuery<T> → EF Core SqlQuery / FromSql | 💡 | S | | ✅ |
| PTK152 | Data | ToList() before Where / Count / Any → query on IQueryable | ⚙️ | S | | ✅ |
| PTK153 | Data | Include("Nav") → Include(x => x.Nav) | ✅ | S | | ✅ |
| PTK154 | Data | Tracking queries in read-only code → AsNoTracking() | 💡 | I | | ✅ |
| PTK155 | Data | SaveChanges() inside a loop → once after the loop | 💡 | S | | ✅ |
| PTK156 | Data | ExecuteSqlCommand → ExecuteSqlRaw / ExecuteSqlInterpolated | ✅ | S | | ✅ |
| PTK157 | Data | Load, change and save loops → ExecuteUpdate / ExecuteDelete | 💡 | I | | ✅ |
| PTK158 | Data | new MyDbContext() in services → injected context / IDbContextFactory | 💡 | S | | ✅ |
| PTK170 | Performance | string += in loops → StringBuilder | ✅ | I | | ✅ |
| PTK171 | Performance | ArrayList / Hashtable → List<T> / Dictionary<TKey, TValue> | 💡 | S | | ✅ |
| PTK172 | Performance | Static lookup tables → FrozenDictionary / FrozenSet | 💡 | I | | ✅ |
| PTK174 | Language | Small IComparer<T> classes → Comparer<T>.Create | 💡 | I | | ✅ |
| PTK175 | Performance | Hand-made URL-safe Base64 → Base64Url | ✅ | I | | ✅ |
| PTK176 | Performance | Skip/Take in a loop → Enumerable.Chunk | 💡 | I | | ✅ |
| PTK177 | Performance | OrderBy().First() / GroupBy().Select(First) → MinBy / MaxBy / DistinctBy | ✅ | I | | ✅ |
| PTK190 | Testing | [ExpectedException] → Assert.ThrowsExactly / Assert.ThrowsException | ✅ | I | | ✅ |
| PTK191 | Testing | MSTest asserts → xUnit asserts | ✅ | I (off) | | ✅ |
| PTK192 | Testing | Thread.Sleep / Task.Delay in tests → FakeTimeProvider | 💡 | I | | ✅ |
| PTK210 | Upgrade | BinaryFormatter → System.Text.Json or another serializer | 💡 | S | | ✅ |
| PTK211 | Upgrade | AppDomain.CreateDomain → AssemblyLoadContext or a separate process | 💡 | S | | ✅ |
| PTK212 | Upgrade | .NET Remoting → gRPC or HTTP | 💡 | S | | ✅ |
| PTK213 | Upgrade | WCF ServiceHost → CoreWCF or gRPC | 💡 | S | | ✅ |
| PTK214 | Upgrade | WCF client proxies → dotnet-svcutil proxy or HTTP client | 💡 | I | | ✅ |
| PTK215 | Upgrade | System.Web in class libraries → abstractions | 💡 | S | | ✅ |
| PTK216 | Upgrade | Code Access Security → remove | 💡 | I | | ✅ |
| PTK217 | Upgrade | Thread.Abort → cancellation tokens | 💡 | S | | ✅ |
| PTK218 | Upgrade | Windows-only APIs → guard with an OS check | 💡 | I | | ✅ |
| PTK219 | Upgrade | System.Drawing in server code → ImageSharp / SkiaSharp | 💡 | I | | ✅ |
| PTK220 | Upgrade | Enterprise Library → modern equivalents | 💡 | I | | ✅ |
| PTK221 | Upgrade | Assembly.LoadFrom → AssemblyLoadContext | 💡 | I | | ✅ |
| PTK222 | Upgrade | HostingEnvironment.QueueBackgroundWorkItem → BackgroundService | 💡 | S | | ✅ |
| PTK223 | Upgrade | Delegate.BeginInvoke → Task.Run | ✅ | S | | ✅ |
| PTK240 | Security | Fast hashes for passwords → PBKDF2 / Identity password hasher | 💡 | S | | ✅ |
| PTK241 | Security | Rfc2898DeriveBytes with SHA-1 → explicit SHA-256 | 💡 | S | | ✅ |
| PTK242 | Security | RNGCryptoServiceProvider → RandomNumberGenerator | ✅ | I | | ✅ |
| PTK243 | Security | Certificate file with a password in code → Key Vault / managed identity | 💡 | S | | ✅ |
| PTK244 | Security | ClientSecretCredential / ClientCertificateCredential → ManagedIdentityCredential | 💡 | S | | ✅ |
| PTK280 | IO | StreamReader + ReadToEnd → File.ReadAllText | ✅ | I | | ✅ |
| PTK281 | IO | Hand-made temp folders → Directory.CreateTempSubdirectory | 💡 | I | | ✅ |
| PTK282 | IO | Directory.GetFiles in loops → EnumerateFiles | ✅ | I | | ✅ |
| PTK300 | Exceptions | Empty catch-all blocks → log, handle or rethrow | 💡 | S | | ✅ |
| PTK301 | Exceptions | logger.LogError(ex.Message) → logger.LogError(ex, "message") | ✅ | S | | ✅ |
| PTK302 | Exceptions | Exception serialization constructors → remove | ⚙️ | I | | ✅ |
| PTK303 | Exceptions | Parse in try/catch → TryParse | ✅ | S | | ✅ |

Numbering leaves gaps per category so related rules stay together.

> This table is the original v1.0 scope (Batches 1–3). The table *Added with batches 4–7* lists the rules of Batches 4–7; their specs are the pages in [rules/](rules/). ID ranges, dropped candidates and differences from the plan are in [RULES.md](../RULES.md).

---

## Detailed specs

These are the design notes. The rule pages in [rules/](rules/) describe the shipped behaviour; where the two differ, the rule page is right and gives the reason.

### PTK001 — Manual JSON read/deserialize → `GetFromJsonAsync` / `ReadFromJsonAsync`

**Detects** (within one method body, consecutive or data-flow-linked statements):

```csharp
var response = await client.GetAsync(url);           // optional
response.EnsureSuccessStatusCode();                  // optional
var json = await response.Content.ReadAsStringAsync();
var model = JsonConvert.DeserializeObject<T>(json);  // or JsonSerializer.Deserialize<T>
```

**Fix variants**
- Full chain with `EnsureSuccessStatusCode` and `response` not otherwise used → `var model = await client.GetFromJsonAsync<T>(url);`
- `response` used elsewhere (headers, status) → keep response, replace last two lines with `var model = await response.Content.ReadFromJsonAsync<T>();`
- No `EnsureSuccessStatusCode` → use `ReadFromJsonAsync` variant (because `GetFromJsonAsync` throws on non-success → behaviour change).

**Requires**: `System.Net.Http.Json.HttpClientJsonExtensions` in compilation (built into net5+; NuGet `System.Net.Http.Json` for net472).
**If unavailable**: info diagnostic PTK001 with message "Add package System.Net.Http.Json to enable this fix".
**Behaviour note**: Newtonsoft-specific `JsonSerializerSettings` passed to `DeserializeObject` → no fix offered (settings don't map 1:1); diagnostic message says why.
**Not flagged**: json string used for anything besides deserialization (logging, caching).

### PTK002 — Manual serialize + `StringContent` → `PostAsJsonAsync` / `PutAsJsonAsync`

```csharp
var json = JsonConvert.SerializeObject(model);
var content = new StringContent(json, Encoding.UTF8, "application/json");
var response = await client.PostAsync(url, content);
// →
var response = await client.PostAsJsonAsync(url, model);
```

Same requirement/unavailable/behaviour rules as PTK001. Also `PutAsync` → `PutAsJsonAsync`, `PatchAsync` → `PatchAsJsonAsync` (net7+ only — check capability).

### PTK003 — `new HttpClient()` per call

**Detects**: `new HttpClient(...)` inside a method body (not a static field initializer / singleton), especially inside `using`.
**Hint**: inject `HttpClient` via `IHttpClientFactory` (`services.AddHttpClient<T>()`), or use a static/shared instance with `SocketsHttpHandler.PooledConnectionLifetime` on net5+.
**Fix**: none in v1 (requires DI changes across files). v2 candidate: "extract to constructor-injected typed client".

### PTK004 — `WebClient` / `HttpWebRequest` → `HttpClient`

On net6+ the SDK already warns (SYSLIB0014). Puthukkon reports it **only for net4x targets**, to give the same nudge before upgrading. Hint only.

### PTK005 — Hand-written retry loop around HTTP

**Detects**: `for`/`while` loop containing an `HttpClient` call inside `try/catch` with `Task.Delay`/`Thread.Sleep`.
**Hint**: `AddStandardResilienceHandler()` (`Microsoft.Extensions.Http.Resilience`) or Polly pipeline.

### PTK010 — Sync-over-async

**Detects**: `.Result`, `.Wait()`, `.GetAwaiter().GetResult()` on `Task`/`ValueTask`.
**Fix** (⚙️): only when the containing method can become `async` safely — i.e. it is private/internal, not an interface implementation/override, not a constructor/property/`Main` in net4x, and all callers are in the same solution (CLI only; IDE fix offers "make method async and await" for the method itself and flags callers via the same rule). In `conservative` mode: hint only.
**Not flagged**: inside `Main` when C# < 7.1; test helper code marked `[Fact]` is flagged with suggestion severity.

### PTK011 — `async void`

**Detects**: `async void` methods that are not event handlers (signature `(object, EventArgs-derived)`) and not overrides.
**Fix**: change return type to `Task`. Callers that ignore the result are left as-is (discard), with a follow-up CA2012/CS4014 being the natural next nudge.

### PTK012 — `Thread.Sleep` in async method → `await Task.Delay`

**Fix**: `Thread.Sleep(x)` → `await Task.Delay(x)`; pass `cancellationToken` if one is in scope.

### PTK013 — `Task.Factory.StartNew` → `Task.Run`

Only when called with just a delegate (no `TaskCreationOptions`, scheduler or `LongRunning`). Async lambdas with `StartNew` are flagged with warning (returns `Task<Task>` bug) and fixed to `Task.Run`.

### PTK020 / PTK021 / PTK022 — Guard clauses

```csharp
if (port == null) throw new ArgumentNullException(nameof(port));
// → ArgumentNullException.ThrowIfNull(port);

if (string.IsNullOrEmpty(name)) throw new ArgumentException(..., nameof(name));
// → ArgumentException.ThrowIfNullOrEmpty(name);

if (count < 0) throw new ArgumentOutOfRangeException(nameof(count));
// → ArgumentOutOfRangeException.ThrowIfNegative(count);
```

**Requires**: `ThrowIfNull` (net6+), `ThrowIfNullOrEmpty` (net7+), `ThrowIfNullOrWhiteSpace` / range helpers (net8+). Capability check per method.
**Behaviour note**: custom exception message is lost → if a non-default message is passed, fix is offered only in `aggressive` mode.
**Also matches**: `?? throw new ArgumentNullException(nameof(x))` in assignments → `ThrowIfNull` + plain assignment (suggestion).
**Check overlap**: CA1510/CA1511/CA1512/CA1513 cover parts of this on net8 SDK. Puthukkon value-add = multi-line `if` blocks, `?? throw`, and consistent fix-all. If overlap is total on target SDK, mark ⛔ for those targets.

### PTK030 / PTK031 — `ConfigurationManager`

**Detects**: `ConfigurationManager.AppSettings["Key"]` / `ConnectionStrings["Name"]`.
**Hint**: bind a strongly-typed options class (`services.Configure<PortOptions>(config.GetSection("Port"))`) or `IConfiguration.GetConnectionString`. In the CLI report, keys are grouped so a suggested options class can be generated (v2: `puthukkon generate options`).

### PTK040 — `INotifyPropertyChanged` boilerplate → `[ObservableProperty]`

```csharp
private string _name;
public string Name
{
    get => _name;
    set { if (_name != value) { _name = value; OnPropertyChanged(); } }   // or SetProperty(ref _name, value)
}
// →
[ObservableProperty]
private string _name;      // or partial property on C# 13+/MVVM Toolkit 8.4+
```

**Requires**: `CommunityToolkit.Mvvm` referenced; containing class becomes `partial` and derives from `ObservableObject` (or has `[INotifyPropertyChanged]`). If the class derives from a custom base, fix adds `[INotifyPropertyChanged]` attribute only when the base doesn't already implement INPC; otherwise hint only (see PTK042).
**Behaviour note**: extra logic in the setter (validation, other `OnPropertyChanged` calls) → map to `[NotifyPropertyChangedFor]` when it's just extra notifications; otherwise, no fix.
**Prefers**: partial-property form when the capability (C# 13 + Toolkit ≥ 8.4) exists — configurable via `puthukkon.mvvm.style = field | partial_property`.

### PTK041 — Hand-written commands → `[RelayCommand]`

```csharp
private ICommand _saveCommand;
public ICommand SaveCommand => _saveCommand ??= new RelayCommand(Save);
private void Save() { ... }
// →
[RelayCommand]
private void Save() { ... }
```

Handles `CanExecute` → `[RelayCommand(CanExecute = nameof(CanSave))]` and async methods → `AsyncRelayCommand`. Command property name must match generated name (`SaveCommand`); otherwise no fix.

### PTK042 — Custom `ViewModelBase` → `ObservableObject`

Hint only: detects a base class implementing `INotifyPropertyChanged` with `SetProperty`/`OnPropertyChanged` helpers duplicated from the toolkit.

### PTK050 — Newtonsoft → System.Text.Json

Info by default; fix only when `puthukkon.json.target = system_text_json` **and** no `JsonSerializerSettings`, no Newtonsoft attributes on the model type (`[JsonProperty]`, converters), no `JObject`/`JToken` usage in the file. Behaviour differences (case sensitivity, field handling) are documented in the rule page; fix adds `JsonSerializerOptions.Web`-equivalent defaults where needed.

### PTK060 — ADO.NET mapping loop → Dapper / EF Core

Detects `while (reader.Read()) { new T { A = reader["A"]... } }`. Hint only; report counts these so teams can size a data-access migration.

### PTK061 — Concatenated SQL

Detects `CommandText` built with `+`/interpolation containing variables. Warning; hint to use parameters. (Security value, not just modernity.) Check overlap with CA2100 and only add value where CA2100 is silent.

### PTK070 / PTK071 — Logging

- PTK070: `Console.WriteLine`/`Debug.WriteLine`/`Trace.*` in projects that reference `Microsoft.Extensions.Logging` (or are ASP.NET) → use `ILogger`. Hint.
- PTK071: `logger.LogInformation($"Port {id} loaded")` → `logger.LogInformation("Port {PortId} loaded", id)`. Fix. Check overlap with CA2254 (which warns but doesn't fix) — Puthukkon provides the fix.

### PTK080 — Hand-rolled caches

Detects a `Dictionary<,>` field accessed inside `lock` blocks with get-or-add semantics. Hint: `ConcurrentDictionary.GetOrAdd` or `IMemoryCache`/`HybridCache`.

### PTK090 — Immutable DTO → `record`

Class with only get-only/init properties, a constructor assigning all of them, and optionally `Equals`/`GetHashCode` → `record`. ⚙️ because records change equality semantics (value equality); offered only when the class already overrides equality or has no equality usage (aggressive mode otherwise).

### PTK091 — `DateTime.Now` → `TimeProvider`

Hint in classes registered in DI / non-static services on net8+: inject `TimeProvider` for testability.

---

## Rule page template (`docs/rules/PTKnnn.md`)

See `docs/03-rule-authoring-guide.md`.
