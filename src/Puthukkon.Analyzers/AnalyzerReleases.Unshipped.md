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
PTK010 | Async | Warning | Sync-over-async .Result / .Wait() / GetAwaiter().GetResult() → await
PTK011 | Async | Warning | async void method → async Task
PTK012 | Async | Warning | Thread.Sleep in async method → await Task.Delay
PTK013 | Async | Info | Task.Factory.StartNew → Task.Run
PTK020 | Guards | Info | Manual null guard → ArgumentNullException.ThrowIfNull
PTK021 | Guards | Info | Manual empty-string guard → ThrowIfNullOrEmpty / ThrowIfNullOrWhiteSpace
PTK022 | Guards | Info | Manual range guard → ArgumentOutOfRangeException helpers
PTK030 | Config | Info | ConfigurationManager.AppSettings → Options pattern
PTK031 | Config | Info | ConfigurationManager.ConnectionStrings → GetConnectionString
PTK040 | Mvvm | Info | INotifyPropertyChanged boilerplate → [ObservableProperty]
PTK041 | Mvvm | Info | Hand-written command property → [RelayCommand]
PTK042 | Mvvm | Info | Custom ViewModelBase → ObservableObject
PTK050 | Json | Info | Newtonsoft.Json JsonConvert → System.Text.Json
PTK060 | Data | Info | ADO.NET reader mapping loop → Dapper / EF Core
PTK061 | Data | Warning | Concatenated SQL → parameterized query
PTK070 | Logging | Info | Console / Debug / Trace output → ILogger
PTK071 | Logging | Info | Interpolated log message → structured message template
PTK080 | Concurrency | Info | lock + Dictionary cache → ConcurrentDictionary / IMemoryCache
PTK090 | Language | Info | Immutable DTO class → record
PTK091 | Language | Info | DateTime.Now in services → TimeProvider
