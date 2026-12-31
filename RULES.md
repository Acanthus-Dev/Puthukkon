# Puthukkon Rules

The full list of Puthukkon rules, grouped into delivery batches. Batches 1–3 (25 rules) are the committed v1.0 scope and have detailed specs in [docs/02-rules-catalog.md](docs/02-rules-catalog.md). Batches 4–7 (122 rules) were planned for later but also ship with v1.0; their specs are the rule pages in [docs/rules](docs/rules). All 147 rules are implemented. Three candidates were dropped because the SDK covers them (see [below](#considered-and-dropped-already-covered-by-built-in-analyzers)).

**Legend**

| Symbol | Meaning |
|---|---|
| ✅ | Automatic code fix |
| ⚙️ | Code fix with a behaviour note — most need `aggressive` mode or an option; see the rule page |
| 💡 | Hint only (no automatic fix) |
| W / S / I | Default severity: Warning / Suggestion / Info |
| 🔍 | Partial overlap with a built-in analyzer — Puthukkon adds the fix or covers .NET Framework where the built-in rule doesn't |

Per ADR-0004, rules introduced after v1.0 ship at Suggestion or Info severity and can be raised per repo in `.editorconfig`.

## Batches

| Batch | Release | Theme | Rules |
|---|---|---|---|
| **1** | v0.1 (M1 – MVP) | Core boilerplate: HTTP JSON, async, guards, config, MVVM | 10 |
| **2** | v0.3 (M3) | More HTTP, async, guards, config, MVVM, logging, caching | 10 |
| **3** | v1.0 (M4) | JSON, data, language | 5 |
| **4** | v1.0 | Web API & services: ASP.NET, DI, caching & Redis, Azure identity, exceptions, threading | 34 |
| **5** | v1.0 | WPF, Entity Framework, data access, logging libraries | 19 |
| **6** | v1.0 | .NET 10 upgrade readiness: APIs and patterns blocked or obsolete on modern .NET | 27 |
| **7** | v1.0 | Polish: modern BCL APIs, collections, performance, testing, security, I/O | 42 |
| | | **Total** | **147** |

## ID ranges

| Range | Category | Range | Category |
|---|---|---|---|
| 001–009 | HTTP | 100–129 | ASP.NET |
| 010–019 | Async | 130–139 | Dependency injection |
| 020–029 | Guards | 140–149 | Caching & Redis |
| 030–039 | Config | 150–169 | Entity Framework |
| 040–049 | WPF / MVVM | 170–189 | Collections, strings & performance |
| 050–059 | JSON | 190–209 | Testing |
| 060–069 | Data (ADO.NET) | 210–239 | .NET 10 upgrade readiness |
| 070–079 | Logging | 240–259 | Security & Azure identity |
| 080–089 | Concurrency & threading | 280–299 | File I/O |
| 090–099 | Language & BCL | 300–319 | Exceptions |

---

# Batches 1–3 (v1.0 scope)

| ID | Category | Rule | Fix | Sev | Batch |
|---|---|---|---|---|---|
| [PTK001](#ptk001) | HTTP | Manual JSON read/deserialize → `GetFromJsonAsync` | ✅ | W | 1 |
| [PTK002](#ptk002) | HTTP | Manual serialize + `StringContent` → `PostAsJsonAsync` | ✅ | W | 1 |
| [PTK003](#ptk003) | HTTP | `new HttpClient()` per call → `IHttpClientFactory` | 💡 | W | 1 |
| [PTK010](#ptk010) | Async | `.Result` / `.Wait()` → `await` | ⚙️ | W | 1 |
| [PTK011](#ptk011) | Async | `async void` → `async Task` | ✅ | W | 1 |
| [PTK020](#ptk020) | Guards | Null guard → `ArgumentNullException.ThrowIfNull` | ✅ | S | 1 |
| [PTK021](#ptk021) | Guards | String guard → `ThrowIfNullOrEmpty` / `ThrowIfNullOrWhiteSpace` | ✅ | S | 1 |
| [PTK030](#ptk030) | Config | `ConfigurationManager.AppSettings` → Options pattern | 💡 | I | 1 |
| [PTK040](#ptk040) | WPF/MVVM | INPC boilerplate → `[ObservableProperty]` | ✅ | S | 1 |
| [PTK041](#ptk041) | WPF/MVVM | Hand-written commands → `[RelayCommand]` | ✅ | S | 1 |
| [PTK004](#ptk004) | HTTP | `WebClient` / `HttpWebRequest` → `HttpClient` | 💡 | W | 2 |
| [PTK005](#ptk005) | HTTP | Hand-written retry loop → resilience handler | 💡 | I | 2 |
| [PTK012](#ptk012) | Async | `Thread.Sleep` in async → `await Task.Delay` | ✅ | W | 2 |
| [PTK013](#ptk013) | Async | `Task.Factory.StartNew` → `Task.Run` | ✅ | S | 2 |
| [PTK022](#ptk022) | Guards | Range guard → `ArgumentOutOfRangeException.ThrowIfNegative` etc. | ✅ | S | 2 |
| [PTK031](#ptk031) | Config | `ConfigurationManager.ConnectionStrings` → `GetConnectionString` | 💡 | I | 2 |
| [PTK042](#ptk042) | WPF/MVVM | Custom `ViewModelBase` → `ObservableObject` | 💡 | I | 2 |
| [PTK070](#ptk070) | Logging | `Console` / `Debug.WriteLine` → `ILogger` | 💡 | S | 2 |
| [PTK071](#ptk071) | Logging | Interpolated log message → structured template | ✅ | S | 2 |
| [PTK080](#ptk080) | Concurrency | `lock` + `Dictionary` cache → `ConcurrentDictionary` / `IMemoryCache` | 💡 | I | 2 |
| [PTK050](#ptk050) | JSON | Newtonsoft → `System.Text.Json` | ⚙️ | I | 3 |
| [PTK060](#ptk060) | Data | ADO.NET reader mapping loop → Dapper / EF Core | 💡 | I | 3 |
| [PTK061](#ptk061) | Data | Concatenated SQL → parameterized query | 💡 | W | 3 |
| [PTK090](#ptk090) | Language | Immutable DTO class → `record` | ⚙️ | I | 3 |
| [PTK091](#ptk091) | Language | `DateTime.Now` in services → `TimeProvider` | 💡 | I | 3 |

Batches 1–3: 25 rules · 11 automatic fixes · 3 behaviour-note fixes · 11 hints.


---

# Batch 4 — Web API & services

Focus: the patterns in .NET Framework Web API and modern ASP.NET Core services — controllers, DI, caching, Redis, Azure identity, exceptions, background work.

| ID | Rule (old → new) | Fix | Sev | Notes |
|---|---|---|---|---|
| [PTK009](docs/rules/PTK009.md) | Changing `HttpClient.DefaultRequestHeaders` per request → per-request `HttpRequestMessage` headers | 💡 | S | Shared client headers aren't thread-safe |
| [PTK014](docs/rules/PTK014.md) | `Task.WaitAll` / `WaitAny` in async method → `await Task.WhenAll` / `WhenAny` | ✅ | S | |
| [PTK015](docs/rules/PTK015.md) | `ContinueWith` chains → `await` | 💡 | S | Exception/context semantics differ |
| [PTK017](docs/rules/PTK017.md) | Sync I/O (`File.ReadAllText`, `Stream.Read`) inside async method → async overload | ✅ | S | 🔍 CA1849 (opt-in); adds .NET Framework coverage |
| [PTK018](docs/rules/PTK018.md) | `while (true) { …; await Task.Delay(x); }` polling → `PeriodicTimer` | 💡 | I | .NET 6+ |
| [PTK023](docs/rules/PTK023.md) | Custom `Guard.NotNull(x, nameof(x))` helpers → BCL throw helpers | ✅ | S | Helper names configurable |
| [PTK033](docs/rules/PTK033.md) | Hard-coded connection strings, URLs or secrets in code → configuration / Key Vault | 💡 | S | Pattern-based detection |
| [PTK081](docs/rules/PTK081.md) | `BackgroundWorker` → `async`/`await` + `IProgress<T>` | 💡 | S | |
| [PTK082](docs/rules/PTK082.md) | `new Thread(...)` / `ThreadPool.QueueUserWorkItem` for short work → `Task.Run` | ⚙️ | S | Fix for `QueueUserWorkItem`; hint for `Thread` |
| [PTK083](docs/rules/PTK083.md) | `System.Timers.Timer` / `Threading.Timer` loops in services → `BackgroundService` + `PeriodicTimer` | 💡 | I | |
| [PTK086](docs/rules/PTK086.md) | `Monitor` / `lock`-style blocking around async work → `SemaphoreSlim.WaitAsync` | 💡 | S | |
| [PTK100](docs/rules/PTK100.md) | `HttpContext.Current` → injected `HttpContext` / `IHttpContextAccessor` | 💡 | S | |
| [PTK103](docs/rules/PTK103.md) | `Request.CreateResponse(HttpStatusCode.OK, x)` → `Ok(x)` | ⚙️ | S | Works in Web API 2 and ASP.NET Core |
| [PTK104](docs/rules/PTK104.md) | Manual `if (!ModelState.IsValid) return BadRequest(ModelState)` → `[ApiController]` automatic validation | ✅ | S | ASP.NET Core only |
| [PTK107](docs/rules/PTK107.md) | try/catch in every action → `IExceptionHandler` + ProblemDetails | 💡 | S | .NET 8+ |
| [PTK113](docs/rules/PTK113.md) | Manual JWT validation in actions → `AddAuthentication().AddJwtBearer()` | 💡 | S | |
| [PTK115](docs/rules/PTK115.md) | Hand-written health-check controller → `AddHealthChecks` / `MapHealthChecks` | 💡 | I | |
| [PTK130](docs/rules/PTK130.md) | Unity container registrations → `Microsoft.Extensions.DependencyInjection` | 💡 | I | |
| [PTK131](docs/rules/PTK131.md) | Autofac basic registrations → MS DI | 💡 | I | Only when no Autofac-only features are used |
| [PTK132](docs/rules/PTK132.md) | Ninject bindings → MS DI | 💡 | I | |
| [PTK133](docs/rules/PTK133.md) | Service locator (`container.Resolve<T>()`, `GetService` in business code) → constructor injection | 💡 | S | |
| [PTK134](docs/rules/PTK134.md) | Static singleton `Instance` property → DI singleton registration | 💡 | I | |
| [PTK135](docs/rules/PTK135.md) | `(T)provider.GetService(typeof(T))` → `GetRequiredService<T>()` | ✅ | S | |
| [PTK140](docs/rules/PTK140.md) | `System.Runtime.Caching.MemoryCache` → `IMemoryCache` | 💡 | S | |
| [PTK141](docs/rules/PTK141.md) | `HttpRuntime.Cache` / `HttpContext.Cache` → `IMemoryCache` | 💡 | S | |
| [PTK142](docs/rules/PTK142.md) | Hand-rolled memory + Redis two-level cache → `HybridCache` | 💡 | I | .NET 9+ |
| [PTK143](docs/rules/PTK143.md) | `ConnectionMultiplexer.Connect` per call → shared singleton multiplexer | 💡 | S | StackExchange.Redis |
| [PTK144](docs/rules/PTK144.md) | Sync Redis calls (`StringGet`, `HashSet`) in async methods → `…Async` overloads | ✅ | S | |
| [PTK145](docs/rules/PTK145.md) | Check-then-set cache code (stampede risk) → `GetOrCreateAsync` / `HybridCache` | 💡 | I | |
| [PTK243](docs/rules/PTK243.md) | Certificate loaded from a file with a password in code → Key Vault / managed identity | 💡 | S | |
| [PTK244](docs/rules/PTK244.md) | `ClientSecretCredential` / certificate credential in Azure-hosted code → `ManagedIdentityCredential` / `DefaultAzureCredential` | 💡 | S | Azure SDK |
| [PTK300](docs/rules/PTK300.md) | Empty `catch { }` / `catch (Exception) { }` → log and handle or rethrow | 💡 | S | 🔍 CA1031 is broader |
| [PTK301](docs/rules/PTK301.md) | `logger.LogError(ex.Message)` → `logger.LogError(ex, "message")` | ✅ | S | Keeps the stack trace |
| [PTK303](docs/rules/PTK303.md) | `int.Parse` (and similar) in try/catch for flow control → `TryParse` | ✅ | S | |

**Batch 4: 34 rules**

---

# Batch 5 — WPF, Entity Framework, data access, logging libraries

| ID | Rule (old → new) | Fix | Sev | Notes |
|---|---|---|---|---|
| [PTK035](docs/rules/PTK035.md) | `Properties.Settings.Default` → options / user settings service | 💡 | I | |
| [PTK043](docs/rules/PTK043.md) | `Dispatcher.Invoke(new Action(...))` → `Dispatcher.InvokeAsync(() => …)` | ✅ | S | |
| [PTK044](docs/rules/PTK044.md) | Code-behind `Click` handler calling a view-model method → command binding | 💡 | I | |
| [PTK045](docs/rules/PTK045.md) | Custom bool → Visibility converter → built-in `BooleanToVisibilityConverter` | 💡 | I | |
| [PTK046](docs/rules/PTK046.md) | Hand-written `INotifyDataErrorInfo` → `ObservableValidator` | 💡 | I | MVVM Toolkit |
| [PTK047](docs/rules/PTK047.md) | Custom messenger / event aggregator → `WeakReferenceMessenger` | 💡 | I | MVVM Toolkit |
| [PTK062](docs/rules/PTK062.md) | `System.Data.SqlClient` → `Microsoft.Data.SqlClient` | ⚙️ | I | `Encrypt` defaults to true in v4+ |
| [PTK063](docs/rules/PTK063.md) | Sync ADO.NET calls (`ExecuteReader`, `Open`) in async methods → async overloads | ✅ | S | 🔍 CA1849 (opt-in) |
| [PTK072](docs/rules/PTK072.md) | log4net `ILog` calls → `ILogger<T>` | 💡 | I | |
| [PTK073](docs/rules/PTK073.md) | NLog `Logger` calls → `ILogger<T>` | 💡 | I | |
| [PTK150](docs/rules/PTK150.md) | EF6 (`System.Data.Entity`) usage → EF Core migration marker | 💡 | I | Report counts usage per project |
| [PTK151](docs/rules/PTK151.md) | EF6 `Database.SqlQuery<T>` → EF Core `Database.SqlQuery<T>` / `FromSql` | 💡 | S | EF Core 8+ |
| [PTK152](docs/rules/PTK152.md) | `ToList()` before `Where` / `Count` / `Any` (client evaluation) → query on `IQueryable` | ⚙️ | S | Can change string comparison semantics |
| [PTK153](docs/rules/PTK153.md) | `.Include("Nav")` string → `.Include(x => x.Nav)` | ✅ | S | |
| [PTK154](docs/rules/PTK154.md) | Tracking queries in read-only paths → `AsNoTracking()` | 💡 | I | |
| [PTK155](docs/rules/PTK155.md) | `SaveChanges()` inside a loop → single `SaveChanges()` after the loop | 💡 | S | |
| [PTK156](docs/rules/PTK156.md) | `ExecuteSqlCommand` → `ExecuteSql` / `ExecuteSqlInterpolated` | ✅ | S | |
| [PTK157](docs/rules/PTK157.md) | Load–modify–save loops for bulk changes → `ExecuteUpdate` / `ExecuteDelete` | 💡 | I | EF Core 7+ |
| [PTK158](docs/rules/PTK158.md) | `new MyDbContext()` in services → injected context / `IDbContextFactory<T>` | 💡 | S | |

**Batch 5: 19 rules**

---

# Batch 6 — .NET 10 upgrade readiness

Flags code that is unsupported, obsolete or Windows-only on modern .NET, so a .NET Framework 4.7.2 codebase can be made upgrade-ready before the framework switch. Most rules report only on .NET Framework targets — on modern .NET the SDK or compiler already reports them.

| ID | Rule (old → new) | Fix | Sev | Notes |
|---|---|---|---|---|
| [PTK006](docs/rules/PTK006.md) | `ServicePointManager` settings (TLS, connection limits) → `SocketsHttpHandler` / OS defaults | 💡 | I | |
| [PTK024](docs/rules/PTK024.md) | Code Contracts (`Contract.Requires`) → BCL throw helpers | ⚙️ | S | Not supported on modern .NET |
| [PTK034](docs/rules/PTK034.md) | Custom `IConfigurationSectionHandler` / `ConfigurationSection` → options binding | 💡 | I | |
| [PTK052](docs/rules/PTK052.md) | `JavaScriptSerializer` / `DataContractJsonSerializer` → `System.Text.Json` | ⚙️ | S | `JavaScriptSerializer` not on modern .NET |
| [PTK101](docs/rules/PTK101.md) | Web API 2 `ApiController` → ASP.NET Core `ControllerBase` + `[ApiController]` | 💡 | I | |
| [PTK102](docs/rules/PTK102.md) | `IHttpActionResult` / `HttpResponseMessage` returns → `IActionResult` / `ActionResult<T>` | 💡 | I | |
| [PTK105](docs/rules/PTK105.md) | `Global.asax` `Application_Start` setup → `Program.cs` host builder | 💡 | I | |
| [PTK106](docs/rules/PTK106.md) | `[RoutePrefix]` + `[Route]` → `[Route("api/[controller]")]` | 💡 | I | |
| [PTK110](docs/rules/PTK110.md) | `Session["key"]` → ASP.NET Core session / distributed cache | 💡 | I | |
| [PTK111](docs/rules/PTK111.md) | `Server.MapPath` / `HostingEnvironment.MapPath` → `IWebHostEnvironment.ContentRootPath` | 💡 | I | |
| [PTK112](docs/rules/PTK112.md) | OWIN `Startup` / `IAppBuilder` → ASP.NET Core middleware | 💡 | I | |
| [PTK171](docs/rules/PTK171.md) | `ArrayList` / `Hashtable` → `List<T>` / `Dictionary<TKey,TValue>` | 💡 | S | |
| [PTK210](docs/rules/PTK210.md) | `BinaryFormatter` → `System.Text.Json` / other serializer | 💡 | S | Removed in .NET 9 |
| [PTK211](docs/rules/PTK211.md) | `AppDomain.CreateDomain` → `AssemblyLoadContext` / separate process | 💡 | S | |
| [PTK212](docs/rules/PTK212.md) | .NET Remoting (`MarshalByRefObject`, `RemotingServices`) → gRPC / HTTP | 💡 | S | |
| [PTK213](docs/rules/PTK213.md) | WCF service hosting (`ServiceHost`) → CoreWCF / gRPC | 💡 | S | |
| [PTK214](docs/rules/PTK214.md) | WCF client proxies (`ClientBase<T>`) → `dotnet-svcutil` proxy / HTTP client | 💡 | I | |
| [PTK215](docs/rules/PTK215.md) | `System.Web` dependency in class libraries → abstractions | 💡 | S | |
| [PTK216](docs/rules/PTK216.md) | Code Access Security (`[SecurityPermission]`, `PermissionSet`) → remove | 💡 | I | |
| [PTK217](docs/rules/PTK217.md) | `Thread.Abort` / `Thread.Suspend` → cancellation tokens | 💡 | S | |
| [PTK218](docs/rules/PTK218.md) | Windows-only APIs (Registry, EventLog, WMI) without OS guard → `OperatingSystem.IsWindows()` guard | 💡 | I | 🔍 CA1416 on modern .NET |
| [PTK219](docs/rules/PTK219.md) | `System.Drawing` in server code → ImageSharp / SkiaSharp | 💡 | I | |
| [PTK220](docs/rules/PTK220.md) | Enterprise Library (`Microsoft.Practices.*`) → modern equivalents | 💡 | I | |
| [PTK221](docs/rules/PTK221.md) | `Assembly.LoadFrom` / GAC assumptions → `AssemblyLoadContext` | 💡 | I | |
| [PTK222](docs/rules/PTK222.md) | `HostingEnvironment.QueueBackgroundWorkItem` → `BackgroundService` | 💡 | S | |
| [PTK223](docs/rules/PTK223.md) | `Delegate.BeginInvoke` / `EndInvoke` → `Task.Run` | ✅ | S | Throws on modern .NET |
| [PTK302](docs/rules/PTK302.md) | Exception serialization constructors / `ISerializable` on exceptions → remove | ⚙️ | I | SYSLIB0051 on .NET 8+ |

**Batch 6: 27 rules**

---

# Batch 7 — Polish: modern APIs, performance, testing, security, I/O

| ID | Rule (old → new) | Fix | Sev | Notes |
|---|---|---|---|---|
| [PTK007](docs/rules/PTK007.md) | Query strings built by concatenation → `QueryHelpers.AddQueryString` / `QueryString` | 💡 | I | |
| [PTK008](docs/rules/PTK008.md) | Manual Basic auth header (`"Basic " + Convert.ToBase64String(...)`) → `AuthenticationHeaderValue` | ✅ | I | |
| [PTK016](docs/rules/PTK016.md) | Manual APM `BeginX`/`EndX` wrapping → built-in async API / `Task.Factory.FromAsync` | 💡 | I | |
| [PTK019](docs/rules/PTK019.md) | Buffering paged API results into a list → `IAsyncEnumerable<T>` + `await foreach` | 💡 | I | |
| [PTK032](docs/rules/PTK032.md) | Scattered `Environment.GetEnvironmentVariable` → `IConfiguration` | 💡 | I | |
| [PTK051](docs/rules/PTK051.md) | `JObject.Parse` + indexer access for known shapes → typed deserialization | 💡 | I | |
| [PTK053](docs/rules/PTK053.md) | Reflection-based `System.Text.Json` in hot or AOT paths → source-generated `JsonSerializerContext` | 💡 | I | |
| [PTK054](docs/rules/PTK054.md) | `new XmlSerializer(type, extraTypes)` per call → cached instance | 💡 | S | That overload leaks assemblies |
| [PTK064](docs/rules/PTK064.md) | `DataSet` / `DataTable` used as DTOs → typed models | 💡 | I | |
| [PTK065](docs/rules/PTK065.md) | `Parameters.AddWithValue` → typed `Parameters.Add(name, SqlDbType)` | 💡 | I | Avoids plan-cache and conversion issues |
| [PTK066](docs/rules/PTK066.md) | Manual `BeginTransaction` / `Commit` / `Rollback` try/catch → `using var tx` | 💡 | I | |
| [PTK074](docs/rules/PTK074.md) | Static Serilog `Log.Information` in library code → `ILogger<T>` | 💡 | I | |
| [PTK075](docs/rules/PTK075.md) | Hot-path `logger.LogX(...)` calls → `[LoggerMessage]` source-generated methods | 💡 | I | 🔍 CA1848 flags but has no fix |
| [PTK085](docs/rules/PTK085.md) | `ManualResetEvent` / `AutoResetEvent` in async code → `SemaphoreSlim` / `TaskCompletionSource` | 💡 | I | |
| [PTK087](docs/rules/PTK087.md) | `BlockingCollection` + threads producer/consumer → `Channel<T>` | 💡 | I | |
| [PTK092](docs/rules/PTK092.md) | `Tuple<T1,T2>` / `.Item1` → named value tuples | ✅ | I | |
| [PTK093](docs/rules/PTK093.md) | `string.Format("{0} {1}", a, b)` → interpolated string | ✅ | I | |
| [PTK094](docs/rules/PTK094.md) | Full dispose pattern on classes with only managed resources → simple `Dispose` | 💡 | I | |
| [PTK095](docs/rules/PTK095.md) | Manual copy constructors / `ICloneable` on DTOs → `record` + `with` | 💡 | I | |
| [PTK096](docs/rules/PTK096.md) | `DateTime` used for date-only or time-only values → `DateOnly` / `TimeOnly` | 💡 | I | .NET 6+ |
| [PTK097](docs/rules/PTK097.md) | `new Stopwatch()` + `Start` / `Stop` for elapsed time → `Stopwatch.GetTimestamp()` / `GetElapsedTime` | ✅ | I | .NET 7+ |
| [PTK098](docs/rules/PTK098.md) | `new Random()` per call → `Random.Shared` | ✅ | I | .NET 6+ |
| [PTK099](docs/rules/PTK099.md) | `Guid.NewGuid()` for sortable database keys → `Guid.CreateVersion7()` | 💡 | I | .NET 9+ |
| [PTK108](docs/rules/PTK108.md) | Manual CORS headers in code → CORS middleware | 💡 | I | |
| [PTK109](docs/rules/PTK109.md) | Simple CRUD controllers → Minimal APIs | 💡 | I | Off by default (style choice) |
| [PTK114](docs/rules/PTK114.md) | Swashbuckle setup on .NET 9+ → built-in `AddOpenApi` | 💡 | I | |
| [PTK116](docs/rules/PTK116.md) | Hand-written throttling code → `AddRateLimiter` | 💡 | I | |
| [PTK170](docs/rules/PTK170.md) | `string +=` inside loops → `StringBuilder` | ✅ | I | |
| [PTK172](docs/rules/PTK172.md) | Static lookup dictionaries/sets built once → `FrozenDictionary` / `FrozenSet` | 💡 | I | .NET 8+ |
| [PTK174](docs/rules/PTK174.md) | Small `IComparer<T>` classes → `Comparer<T>.Create` / `OrderBy` | 💡 | I | |
| [PTK175](docs/rules/PTK175.md) | Manual URL-safe Base64 (`Replace('+','-')…`) → `Base64Url` | ✅ | I | .NET 9+ |
| [PTK176](docs/rules/PTK176.md) | Manual chunking loops → `Enumerable.Chunk` | 💡 | I | .NET 6+ |
| [PTK177](docs/rules/PTK177.md) | `OrderBy(...).First()` / `GroupBy(...).Select(g => g.First())` → `MaxBy` / `MinBy` / `DistinctBy` | ✅ | I | .NET 6+ |
| [PTK190](docs/rules/PTK190.md) | `[ExpectedException]` → `Assert.Throws` / `Assert.ThrowsException` | ✅ | I | |
| [PTK191](docs/rules/PTK191.md) | MSTest asserts → xUnit asserts (during framework migration) | ✅ | I | Opt-in only |
| [PTK192](docs/rules/PTK192.md) | `Thread.Sleep` / real clock in tests → `FakeTimeProvider` | 💡 | I | |
| [PTK240](docs/rules/PTK240.md) | `MD5` / `SHA1` for password hashing → PBKDF2 / ASP.NET Identity hasher | 💡 | S | 🔍 CA5350/CA5351 flag weak hashes generally |
| [PTK241](docs/rules/PTK241.md) | `new Rfc2898DeriveBytes(...)` → `Rfc2898DeriveBytes.Pbkdf2(...)` with SHA-256 | 💡 | S | 🔍 SYSLIB0041 on .NET 6+; covers .NET Framework |
| [PTK242](docs/rules/PTK242.md) | `RNGCryptoServiceProvider` → `RandomNumberGenerator.GetBytes` | ✅ | I | 🔍 SYSLIB0023 on .NET 6+; covers .NET Framework |
| [PTK280](docs/rules/PTK280.md) | `FileStream` + `StreamReader` read-all boilerplate → `File.ReadAllTextAsync` | ✅ | I | |
| [PTK281](docs/rules/PTK281.md) | Hand-made temp paths (`GetTempPath() + Guid`) → `Directory.CreateTempSubdirectory` | 💡 | I | .NET 7+ |
| [PTK282](docs/rules/PTK282.md) | `Directory.GetFiles` on large folders → `EnumerateFiles` | ✅ | I | |

**Batch 7: 42 rules**

---

## Considered and dropped (already covered by built-in analyzers)

These came up during planning but the .NET SDK already reports and usually fixes them, so Puthukkon won't duplicate them:

| Pattern | Built-in rule |
|---|---|
| `throw ex;` → `throw;` | CA2200 |
| `Count() > 0` → `Any()` | CA1827 |
| `ContainsKey` + indexer → `TryGetValue` | CA1854 |
| `new JsonSerializerOptions()` per call → cached | CA1869 |
| `ObjectDisposedException` manual check → `ThrowIf` | CA1513 |
| `Regex` in hot path → `[GeneratedRegex]` | SYSLIB1045 |
| `BitConverter.ToString().Replace("-", "")` → `Convert.ToHexString` | CA1872 |
| `Enum.Parse(typeof(T), s)` → `Enum.Parse<T>(s)` | CA2263 |
| Not forwarding `CancellationToken` | CA2016 |
| Disabled certificate validation callback | CA5359 |
| `FromSqlRaw` with interpolation | EF1002 (EF Core analyzer) |
| Collection initializers → collection expressions | IDE0028 / IDE0300 series |
| `switch` statement → `switch` expression | IDE0066 |
| `OnPropertyChanged("Name")` → `nameof(Name)` (was PTK048) | CA1507 |
| `lock (object)` → `System.Threading.Lock` (was PTK084) | IDE0330 |
| `Substring` chains → `AsSpan()` (was PTK173) | CA1846 |

The IDs PTK048, PTK084 and PTK173 stay reserved.

## Differences from the plan

Some fixes turned out to be unsafe in general. Golden rule 4 wins over the plan:

| Rule | Planned | Now | Reason |
|---|---|---|---|
| PTK024 | ✅ | ⚙️ | The check starts to work: callers that passed `null` unnoticed now get an exception |
| PTK075 | ✅ | 💡 | Needs a new partial method, a name for it and a partial class; that is a design decision |
| PTK103 | ✅ | ⚙️ | The return type of the action changes, which callers and tests can see |
| PTK151 | ✅ | 💡 | EF6 code cannot be fixed to compile before the project uses EF Core |
| PTK170 | ⚙️ | ✅ | Only offered when the text is not read inside the loop, so nothing changes |
| PTK191 | ⚙️ | ✅ (off) | The rule itself is opt-in |
| PTK241 | ✅ | 💡 | Other parameters give other bytes; stored password hashes would stop matching |
| PTK302 | ✅ | ⚙️ | Exceptions that cross an AppDomain border on .NET Framework can no longer be recreated there |

---

# Batches 1–3 in detail

## HTTP

### PTK001
**Manual JSON read/deserialize → `GetFromJsonAsync`** · ✅ · Warning · ⭐ MVP

```csharp
// Before
var response = await client.GetAsync($"ports/{id}");
response.EnsureSuccessStatusCode();
var json = await response.Content.ReadAsStringAsync();
var port = JsonConvert.DeserializeObject<Port>(json);

// After
var port = await client.GetFromJsonAsync<Port>($"ports/{id}");
```

If `response` is used elsewhere, or there is no `EnsureSuccessStatusCode`, the fix uses `response.Content.ReadFromJsonAsync<Port>()` instead to keep behaviour. Requires `System.Net.Http.Json` (built in on .NET 5+, NuGet on .NET Framework).

### PTK002
**Manual serialize + `StringContent` → `PostAsJsonAsync`** · ✅ · Warning · ⭐ MVP

```csharp
// Before
var json = JsonConvert.SerializeObject(port);
var content = new StringContent(json, Encoding.UTF8, "application/json");
var response = await client.PostAsync("ports", content);

// After
var response = await client.PostAsJsonAsync("ports", port);
```

Also `PutAsync` → `PutAsJsonAsync` and `PatchAsync` → `PatchAsJsonAsync` (.NET 7+).

### PTK003
**`new HttpClient()` per call → `IHttpClientFactory`** · 💡 · Warning · ⭐ MVP

```csharp
// Before
using (var client = new HttpClient())
{
    return await client.GetStringAsync(url);
}

// After (suggested)
public PortClient(HttpClient client) => _client = client;   // services.AddHttpClient<PortClient>();
return await _client.GetStringAsync(url);
```

Creating a client per call can exhaust sockets. A hint for now because the fix needs DI changes across files.

### PTK004
**`WebClient` / `HttpWebRequest` → `HttpClient`** · 💡 · Warning

```csharp
// Before
var text = new WebClient().DownloadString(url);

// After (suggested)
var text = await httpClient.GetStringAsync(url);
```

Reported only for .NET Framework targets (the .NET 6+ SDK already warns with SYSLIB0014).

### PTK005
**Hand-written retry loop → resilience handler** · 💡 · Info

```csharp
// Before
for (var i = 0; i < 3; i++)
{
    try { return await client.GetStringAsync(url); }
    catch (HttpRequestException) { await Task.Delay(1000); }
}

// After (suggested)
services.AddHttpClient<PortClient>().AddStandardResilienceHandler();
```

---

## Async

### PTK010
**Sync-over-async `.Result` / `.Wait()` → `await`** · ⚙️ · Warning · ⭐ MVP

```csharp
// Before
public Port Load(int id) => _repo.GetPortAsync(id).Result;

// After
public async Task<Port> LoadAsync(int id) => await _repo.GetPortAsync(id);
```

Also covers `.GetAwaiter().GetResult()`. Fixed automatically only when the method can safely become async (private/internal, not an override or interface member). Otherwise a hint.

### PTK011
**`async void` → `async Task`** · ✅ · Warning · ⭐ MVP

```csharp
// Before
private async void RefreshCache() { await _cache.ReloadAsync(); }

// After
private async Task RefreshCache() { await _cache.ReloadAsync(); }
```

Event handlers (`object sender, EventArgs e`) are not flagged.

### PTK012
**`Thread.Sleep` in async method → `await Task.Delay`** · ✅ · Warning

```csharp
// Before
Thread.Sleep(500);

// After
await Task.Delay(500, cancellationToken);
```

Passes `cancellationToken` when one is in scope.

### PTK013
**`Task.Factory.StartNew` → `Task.Run`** · ✅ · Suggestion

```csharp
// Before
var task = Task.Factory.StartNew(() => Compute());

// After
var task = Task.Run(() => Compute());
```

`StartNew` with an async lambda (returns `Task<Task>`) is raised to Warning.

---

## Guards

### PTK020
**Null guard → `ArgumentNullException.ThrowIfNull`** · ✅ · Suggestion · ⭐ MVP

```csharp
// Before
if (port == null)
{
    throw new ArgumentNullException(nameof(port));
}

// After
ArgumentNullException.ThrowIfNull(port);
```

Also `_port = port ?? throw new ArgumentNullException(nameof(port));`. Requires .NET 6+.

### PTK021
**String guard → `ThrowIfNullOrEmpty` / `ThrowIfNullOrWhiteSpace`** · ✅ · Suggestion · ⭐ MVP

```csharp
// Before
if (string.IsNullOrWhiteSpace(code))
    throw new ArgumentException("Value cannot be empty.", nameof(code));

// After
ArgumentException.ThrowIfNullOrWhiteSpace(code);
```

Requires .NET 7+ (`OrEmpty`) / .NET 8+ (`OrWhiteSpace`). A custom message is lost, so that case is fixed only in `aggressive` mode.

### PTK022
**Range guard → `ArgumentOutOfRangeException` helpers** · ✅ · Suggestion

```csharp
// Before
if (pageSize <= 0) throw new ArgumentOutOfRangeException(nameof(pageSize));

// After
ArgumentOutOfRangeException.ThrowIfNegativeOrZero(pageSize);
```

Requires .NET 8+.

---

## Config

### PTK030
**`ConfigurationManager.AppSettings` → Options pattern** · 💡 · Info · ⭐ MVP

```csharp
// Before
var ttl = int.Parse(ConfigurationManager.AppSettings["CacheTtlSeconds"]);

// After (suggested)
public sealed class CacheOptions { public int TtlSeconds { get; init; } }
services.Configure<CacheOptions>(config.GetSection("Cache"));
public PortService(IOptions<CacheOptions> options) => _ttl = options.Value.TtlSeconds;
```

The CLI report groups keys so a matching options class can be planned (generator planned for v2).

### PTK031
**`ConfigurationManager.ConnectionStrings` → `GetConnectionString`** · 💡 · Info

```csharp
// Before
var cs = ConfigurationManager.ConnectionStrings["Ports"].ConnectionString;

// After (suggested)
var cs = configuration.GetConnectionString("Ports");
```

---

## WPF / MVVM

### PTK040
**INotifyPropertyChanged boilerplate → `[ObservableProperty]`** · ✅ · Suggestion · ⭐ MVP

```csharp
// Before
private string _name;
public string Name
{
    get => _name;
    set
    {
        if (_name != value)
        {
            _name = value;
            OnPropertyChanged();
        }
    }
}

// After
[ObservableProperty]
private string _name;
```

Requires `CommunityToolkit.Mvvm`; the class becomes `partial`. Uses the partial-property style on C# 13+ / Toolkit 8.4+ when `puthukkon.mvvm.style = partial_property`. Setters with extra logic are not fixed.

### PTK041
**Hand-written commands → `[RelayCommand]`** · ✅ · Suggestion · ⭐ MVP

```csharp
// Before
private ICommand _saveCommand;
public ICommand SaveCommand => _saveCommand ??= new RelayCommand(Save, CanSave);
private void Save() { /* ... */ }
private bool CanSave() => IsDirty;

// After
[RelayCommand(CanExecute = nameof(CanSave))]
private void Save() { /* ... */ }
private bool CanSave() => IsDirty;
```

Async methods become `AsyncRelayCommand` automatically.

### PTK042
**Custom `ViewModelBase` → `ObservableObject`** · 💡 · Info

```csharp
// Before
public abstract class ViewModelBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler PropertyChanged;
    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string name = null) { /* ... */ }
}

// After (suggested)
public abstract partial class ViewModelBase : ObservableObject { }
```

---

## JSON

### PTK050
**Newtonsoft → `System.Text.Json`** · ⚙️ · Info

```csharp
// Before
var port = JsonConvert.DeserializeObject<Port>(json);

// After (opt-in)
var port = JsonSerializer.Deserialize<Port>(json, JsonSerializerOptions.Web);
```

Fixed only when `puthukkon.json.target = system_text_json` and the code uses no Newtonsoft settings, attributes or `JObject`.

---

## Data

### PTK060
**ADO.NET reader mapping loop → Dapper / EF Core** · 💡 · Info

```csharp
// Before
while (reader.Read())
{
    ports.Add(new Port { Id = (int)reader["Id"], Name = (string)reader["Name"] });
}

// After (suggested)
var ports = await connection.QueryAsync<Port>("SELECT Id, Name FROM Ports");
```

### PTK061
**Concatenated SQL → parameterized query** · 💡 · Warning

```csharp
// Before
cmd.CommandText = "SELECT * FROM Ports WHERE Code = '" + code + "'";

// After (suggested)
cmd.CommandText = "SELECT * FROM Ports WHERE Code = @code";
cmd.Parameters.AddWithValue("@code", code);
```

---

## Logging

### PTK070
**`Console` / `Debug.WriteLine` → `ILogger`** · 💡 · Suggestion

```csharp
// Before
Console.WriteLine("Cache refreshed");

// After (suggested)
_logger.LogInformation("Cache refreshed");
```

Only in projects that reference `Microsoft.Extensions.Logging` or are ASP.NET apps.

### PTK071
**Interpolated log message → structured template** · ✅ · Suggestion

```csharp
// Before
_logger.LogInformation($"Port {id} loaded in {ms} ms");

// After
_logger.LogInformation("Port {PortId} loaded in {ElapsedMs} ms", id, ms);
```

---

## Concurrency

### PTK080
**`lock` + `Dictionary` cache → `ConcurrentDictionary` / `IMemoryCache`** · 💡 · Info

```csharp
// Before
lock (_sync)
{
    if (!_cache.TryGetValue(id, out var port))
    {
        port = Load(id);
        _cache[id] = port;
    }
    return port;
}

// After (suggested)
return _cache.GetOrAdd(id, Load);   // ConcurrentDictionary<int, Port>
```

---

## Language

### PTK090
**Immutable DTO class → `record`** · ⚙️ · Info

```csharp
// Before
public class PortDto
{
    public PortDto(string code, string name) { Code = code; Name = name; }
    public string Code { get; }
    public string Name { get; }
}

// After
public record PortDto(string Code, string Name);
```

Records use value equality, so the fix is offered only when that can't change behaviour.

### PTK091
**`DateTime.Now` in services → `TimeProvider`** · 💡 · Info

```csharp
// Before
if (entry.CreatedAt < DateTime.UtcNow.AddMinutes(-5)) Refresh();

// After (suggested)
if (entry.CreatedAt < _time.GetUtcNow().AddMinutes(-5)) Refresh();   // inject TimeProvider
```

.NET 8+. Makes time-based logic testable.

---

---

# Configuring rules

```ini
# .editorconfig
[*.cs]
dotnet_diagnostic.PTK020.severity = warning     # raise
dotnet_diagnostic.PTK090.severity = none        # disable
puthukkon.mode = standard                       # conservative | standard | aggressive
puthukkon.mvvm.style = partial_property         # field | partial_property
puthukkon.json.target = keep_newtonsoft         # system_text_json | keep_newtonsoft
```

Suppress one occurrence:

```csharp
#pragma warning disable PTK010 // Reason: legacy entry point
var port = LoadAsync(id).Result;
#pragma warning restore PTK010
```
