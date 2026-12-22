; Unshipped analyzer release
; https://github.com/dotnet/roslyn/blob/main/src/RoslynAnalyzers/Microsoft.CodeAnalysis.Analyzers/ReleaseTrackingAnalyzers.Help.md

### New Rules

Rule ID | Category | Severity | Notes
--------|----------|----------|-------
PTK001 | Http | Warning | Manual JSON read and deserialize → GetFromJsonAsync / ReadFromJsonAsync
PTK002 | Http | Warning | Manual JSON serialize + StringContent → PostAsJsonAsync / PutAsJsonAsync
PTK003 | Http | Warning | new HttpClient() per call → IHttpClientFactory or a shared client
PTK004 | Http | Warning | WebClient / HttpWebRequest → HttpClient
PTK005 | Http | Info | Hand-written HTTP retry loop → resilience handler
PTK006 | Http | Info | ServicePointManager settings → SocketsHttpHandler / OS defaults
PTK007 | Http | Info | Query strings built by concatenation → escaped query strings
PTK008 | Http | Info | Authorization header as a string → AuthenticationHeaderValue
PTK009 | Http | Info | Changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage
PTK010 | Async | Warning | Sync-over-async .Result / .Wait() / GetAwaiter().GetResult() → await
PTK011 | Async | Warning | async void method → async Task
PTK012 | Async | Warning | Thread.Sleep in async method → await Task.Delay
PTK013 | Async | Info | Task.Factory.StartNew → Task.Run
PTK014 | Async | Info | Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny
PTK015 | Async | Info | ContinueWith chains → await
PTK016 | Async | Info | BeginX / EndX → built-in async methods
PTK017 | Async | Info | Synchronous I/O in async methods → async overload
PTK018 | Async | Info | Polling loop with Task.Delay → PeriodicTimer
PTK019 | Async | Info | Paged results collected in a list → IAsyncEnumerable<T>
PTK020 | Guards | Info | Manual null guard → ArgumentNullException.ThrowIfNull
PTK021 | Guards | Info | Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace
PTK022 | Guards | Info | Manual range guard → ArgumentOutOfRangeException helpers
PTK023 | Guards | Info | Custom Guard.NotNull helpers → built-in throw helpers
PTK024 | Guards | Info | Code Contracts → built-in throw helpers
PTK030 | Config | Info | ConfigurationManager.AppSettings → Options pattern
PTK031 | Config | Info | ConfigurationManager.ConnectionStrings → GetConnectionString
PTK032 | Config | Info | Environment.GetEnvironmentVariable → IConfiguration
PTK033 | Config | Info | Hard-coded connection strings and secrets → configuration / Key Vault
PTK034 | Config | Info | Custom ConfigurationSection → options binding
PTK035 | Config | Info | Properties.Settings.Default → options / user settings service
PTK040 | Mvvm | Info | INotifyPropertyChanged boilerplate → [ObservableProperty]
PTK041 | Mvvm | Info | Hand-written command property → [RelayCommand]
PTK042 | Mvvm | Info | Custom ViewModelBase → ObservableObject
PTK043 | Mvvm | Info | Dispatcher.Invoke(new Action(...)) → await Dispatcher.InvokeAsync(...)
PTK044 | Mvvm | Info | Click handler that calls the view model → command binding
PTK045 | Mvvm | Info | Custom bool to Visibility converter → BooleanToVisibilityConverter
PTK046 | Mvvm | Info | Hand-written INotifyDataErrorInfo → ObservableValidator
PTK047 | Mvvm | Info | Custom messenger / event aggregator → WeakReferenceMessenger
PTK050 | Json | Info | Newtonsoft.Json JsonConvert → System.Text.Json
PTK051 | Json | Info | JObject.Parse with fixed property names → typed model
PTK052 | Json | Info | JavaScriptSerializer / DataContractJsonSerializer → System.Text.Json
PTK053 | Json | Info | Reflection-based System.Text.Json in loops → source-generated context
PTK054 | Performance | Info | new XmlSerializer(type, extraTypes) per call → cached instance
PTK060 | Data | Info | ADO.NET reader mapping loop → Dapper / EF Core
PTK061 | Data | Warning | Concatenated SQL → parameterized query
PTK062 | Data | Info | System.Data.SqlClient → Microsoft.Data.SqlClient
PTK063 | Data | Info | Synchronous ADO.NET calls in async methods → async overloads
PTK064 | Data | Info | DataSet / DataTable as return type → typed models
PTK065 | Data | Info | Parameters.AddWithValue → typed parameters
PTK066 | Data | Info | Manual rollback in catch → using for transactions
PTK070 | Logging | Info | Console / Debug / Trace output → ILogger
PTK071 | Logging | Info | Interpolated log message → structured message template
PTK072 | Logging | Info | log4net → ILogger<T>
PTK073 | Logging | Info | NLog loggers → ILogger<T>
PTK074 | Logging | Info | Static Serilog Log in libraries → ILogger<T>
PTK075 | Logging | Info | Logging in loops → [LoggerMessage] methods
PTK080 | Concurrency | Info | lock + Dictionary cache → ConcurrentDictionary / IMemoryCache
PTK081 | Concurrency | Info | BackgroundWorker → async/await and IProgress
PTK082 | Concurrency | Info | new Thread / ThreadPool.QueueUserWorkItem → Task.Run
PTK083 | Concurrency | Info | Timer in a service → BackgroundService + PeriodicTimer
PTK085 | Concurrency | Info | ManualResetEvent / AutoResetEvent in async code → SemaphoreSlim / TaskCompletionSource
PTK086 | Concurrency | Info | Lock around async work → SemaphoreSlim.WaitAsync
PTK087 | Concurrency | Info | BlockingCollection → Channel<T>
PTK090 | Language | Info | Immutable DTO class → record
PTK091 | Language | Info | DateTime.Now in services → TimeProvider
PTK092 | Language | Info | Tuple<T1, T2> → value tuples
PTK093 | Language | Info | string.Format → interpolated string
PTK094 | Language | Info | Full dispose pattern without unmanaged resources → simple Dispose
PTK095 | Language | Info | ICloneable on data classes → record with with-expressions
PTK096 | Language | Info | DateTime for pure dates → DateOnly
PTK097 | Performance | Info | Stopwatch object for one measurement → GetTimestamp / GetElapsedTime
PTK098 | Performance | Info | new Random() → Random.Shared
PTK099 | Data | Info | Guid.NewGuid() for database keys → Guid.CreateVersion7()
PTK100 | Web | Info | HttpContext.Current → injected HttpContext / IHttpContextAccessor
PTK101 | Web | Info | Web API 2 ApiController → ControllerBase with [ApiController]
PTK102 | Web | Info | IHttpActionResult / HttpResponseMessage returns → IActionResult / ActionResult<T>
PTK103 | Web | Info | Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x)
PTK104 | Web | Info | Manual ModelState check → automatic validation by [ApiController]
PTK105 | Web | Info | Global.asax setup → Program.cs
PTK106 | Web | Info | [RoutePrefix] → [Route] on the controller
PTK107 | Web | Info | try/catch in every action → IExceptionHandler + ProblemDetails
PTK108 | Web | Info | Manual CORS headers → CORS middleware
PTK109 | Web | Disabled | Simple controllers → Minimal APIs
PTK110 | Web | Info | Session["key"] → ASP.NET Core session / distributed cache
PTK111 | Web | Info | Server.MapPath / HostingEnvironment.MapPath → IWebHostEnvironment
PTK112 | Web | Info | OWIN Startup → ASP.NET Core middleware
PTK113 | Web | Info | Manual JWT validation → AddAuthentication().AddJwtBearer()
PTK114 | Web | Info | Swashbuckle on .NET 9+ → built-in OpenAPI
PTK115 | Web | Info | Hand-written health check controller → MapHealthChecks
PTK116 | Web | Info | Hand-written throttling → AddRateLimiter
PTK130 | DependencyInjection | Info | Unity container → Microsoft.Extensions.DependencyInjection
PTK131 | DependencyInjection | Info | Autofac with basic registrations → Microsoft.Extensions.DependencyInjection
PTK132 | DependencyInjection | Info | Ninject bindings → Microsoft.Extensions.DependencyInjection
PTK133 | DependencyInjection | Info | Service locator → constructor injection
PTK134 | DependencyInjection | Info | Static singleton Instance property → DI singleton registration
PTK135 | DependencyInjection | Info | (T)provider.GetService(typeof(T)) → GetService<T>() / GetRequiredService<T>()
PTK140 | Caching | Info | System.Runtime.Caching.MemoryCache → IMemoryCache
PTK141 | Caching | Info | HttpRuntime.Cache / HttpContext.Cache → IMemoryCache
PTK142 | Caching | Info | Hand-made memory + Redis cache → HybridCache
PTK143 | Caching | Info | ConnectionMultiplexer.Connect per call → shared multiplexer
PTK144 | Caching | Info | Synchronous Redis calls in async methods → async overloads
PTK145 | Caching | Info | Check-then-set cache code → GetOrCreateAsync / HybridCache
PTK150 | Data | Info | Entity Framework 6 context → EF Core migration marker
PTK151 | Data | Info | EF6 Database.SqlQuery<T> → EF Core SqlQuery / FromSql
PTK152 | Data | Info | ToList() before Where / Count / Any → query on IQueryable
PTK153 | Data | Info | Include("Nav") → Include(x => x.Nav)
PTK154 | Data | Info | Tracking queries in read-only code → AsNoTracking()
PTK155 | Data | Info | SaveChanges() inside a loop → once after the loop
PTK156 | Data | Info | ExecuteSqlCommand → ExecuteSqlRaw / ExecuteSqlInterpolated
PTK157 | Data | Info | Load, change and save loops → ExecuteUpdate / ExecuteDelete
PTK158 | Data | Info | new MyDbContext() in services → injected context / IDbContextFactory
PTK170 | Performance | Info | string += in loops → StringBuilder
PTK171 | Performance | Info | ArrayList / Hashtable → List<T> / Dictionary<TKey, TValue>
PTK172 | Performance | Info | Static lookup tables → FrozenDictionary / FrozenSet
PTK174 | Language | Info | Small IComparer<T> classes → Comparer<T>.Create
PTK175 | Performance | Info | Hand-made URL-safe Base64 → Base64Url
PTK176 | Performance | Info | Skip/Take in a loop → Enumerable.Chunk
PTK177 | Performance | Info | OrderBy().First() / GroupBy().Select(First) → MinBy / MaxBy / DistinctBy
PTK190 | Testing | Info | [ExpectedException] → Assert.ThrowsExactly / Assert.ThrowsException
PTK191 | Testing | Disabled | MSTest asserts → xUnit asserts
PTK192 | Testing | Info | Thread.Sleep / Task.Delay in tests → FakeTimeProvider
PTK210 | Upgrade | Info | BinaryFormatter → System.Text.Json or another serializer
PTK211 | Upgrade | Info | AppDomain.CreateDomain → AssemblyLoadContext or a separate process
PTK212 | Upgrade | Info | .NET Remoting → gRPC or HTTP
PTK213 | Upgrade | Info | WCF ServiceHost → CoreWCF or gRPC
PTK214 | Upgrade | Info | WCF client proxies → dotnet-svcutil proxy or HTTP client
PTK215 | Upgrade | Info | System.Web in class libraries → abstractions
PTK216 | Upgrade | Info | Code Access Security → remove
PTK217 | Upgrade | Info | Thread.Abort → cancellation tokens
PTK218 | Upgrade | Info | Windows-only APIs → guard with an OS check
PTK219 | Upgrade | Info | System.Drawing in server code → ImageSharp / SkiaSharp
PTK220 | Upgrade | Info | Enterprise Library → modern equivalents
PTK221 | Upgrade | Info | Assembly.LoadFrom → AssemblyLoadContext
PTK222 | Upgrade | Info | HostingEnvironment.QueueBackgroundWorkItem → BackgroundService
PTK223 | Upgrade | Info | Delegate.BeginInvoke → Task.Run
PTK240 | Security | Info | Fast hashes for passwords → PBKDF2 / Identity password hasher
PTK241 | Security | Info | Rfc2898DeriveBytes with SHA-1 → explicit SHA-256
PTK242 | Security | Info | RNGCryptoServiceProvider → RandomNumberGenerator
PTK243 | Security | Info | Certificate file with a password in code → Key Vault / managed identity
PTK244 | Security | Info | ClientSecretCredential / ClientCertificateCredential → ManagedIdentityCredential
PTK280 | IO | Info | StreamReader + ReadToEnd → File.ReadAllText
PTK281 | IO | Info | Hand-made temp folders → Directory.CreateTempSubdirectory
PTK282 | IO | Info | Directory.GetFiles in loops → EnumerateFiles
PTK300 | Exceptions | Info | Empty catch-all blocks → log, handle or rethrow
PTK301 | Exceptions | Info | logger.LogError(ex.Message) → logger.LogError(ex, "message")
PTK302 | Exceptions | Info | Exception serialization constructors → remove
PTK303 | Exceptions | Info | Parse in try/catch → TryParse
