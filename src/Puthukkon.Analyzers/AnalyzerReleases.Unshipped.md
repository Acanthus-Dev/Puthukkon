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
PTK009 | Http | Info | Changing HttpClient.DefaultRequestHeaders per request → headers on HttpRequestMessage
PTK010 | Async | Warning | Sync-over-async .Result / .Wait() / GetAwaiter().GetResult() → await
PTK011 | Async | Warning | async void method → async Task
PTK012 | Async | Warning | Thread.Sleep in async method → await Task.Delay
PTK013 | Async | Info | Task.Factory.StartNew → Task.Run
PTK014 | Async | Info | Task.WaitAll / WaitAny in async methods → await Task.WhenAll / WhenAny
PTK015 | Async | Info | ContinueWith chains → await
PTK017 | Async | Info | Synchronous I/O in async methods → async overload
PTK018 | Async | Info | Polling loop with Task.Delay → PeriodicTimer
PTK020 | Guards | Info | Manual null guard → ArgumentNullException.ThrowIfNull
PTK021 | Guards | Info | Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace
PTK022 | Guards | Info | Manual range guard → ArgumentOutOfRangeException helpers
PTK023 | Guards | Info | Custom Guard.NotNull helpers → built-in throw helpers
PTK030 | Config | Info | ConfigurationManager.AppSettings → Options pattern
PTK031 | Config | Info | ConfigurationManager.ConnectionStrings → GetConnectionString
PTK033 | Config | Info | Hard-coded connection strings and secrets → configuration / Key Vault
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
PTK060 | Data | Info | ADO.NET reader mapping loop → Dapper / EF Core
PTK061 | Data | Warning | Concatenated SQL → parameterized query
PTK062 | Data | Info | System.Data.SqlClient → Microsoft.Data.SqlClient
PTK063 | Data | Info | Synchronous ADO.NET calls in async methods → async overloads
PTK070 | Logging | Info | Console / Debug / Trace output → ILogger
PTK071 | Logging | Info | Interpolated log message → structured message template
PTK072 | Logging | Info | log4net → ILogger<T>
PTK073 | Logging | Info | NLog loggers → ILogger<T>
PTK080 | Concurrency | Info | lock + Dictionary cache → ConcurrentDictionary / IMemoryCache
PTK081 | Concurrency | Info | BackgroundWorker → async/await and IProgress
PTK082 | Concurrency | Info | new Thread / ThreadPool.QueueUserWorkItem → Task.Run
PTK083 | Concurrency | Info | Timer in a service → BackgroundService + PeriodicTimer
PTK086 | Concurrency | Info | Lock around async work → SemaphoreSlim.WaitAsync
PTK090 | Language | Info | Immutable DTO class → record
PTK091 | Language | Info | DateTime.Now in services → TimeProvider
PTK100 | Web | Info | HttpContext.Current → injected HttpContext / IHttpContextAccessor
PTK103 | Web | Info | Request.CreateResponse(HttpStatusCode.OK, x) → Ok(x)
PTK104 | Web | Info | Manual ModelState check → automatic validation by [ApiController]
PTK107 | Web | Info | try/catch in every action → IExceptionHandler + ProblemDetails
PTK113 | Web | Info | Manual JWT validation → AddAuthentication().AddJwtBearer()
PTK115 | Web | Info | Hand-written health check controller → MapHealthChecks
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
PTK243 | Security | Info | Certificate file with a password in code → Key Vault / managed identity
PTK244 | Security | Info | ClientSecretCredential / ClientCertificateCredential → ManagedIdentityCredential
PTK300 | Exceptions | Info | Empty catch-all blocks → log, handle or rethrow
PTK301 | Exceptions | Info | logger.LogError(ex.Message) → logger.LogError(ex, "message")
PTK303 | Exceptions | Info | Parse in try/catch → TryParse
