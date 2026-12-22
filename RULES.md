# Puthukkon Rules

All rules available in Puthukkon, with a before/after example for each. Detailed specs (detection shapes, framework requirements, edge cases) live in [docs/02-rules-catalog.md](docs/02-rules-catalog.md).

**Legend**

| Symbol | Meaning |
|---|---|
| ⭐ | MVP rule (milestone M1) |
| ✅ | Automatic code fix |
| ⚙️ | Code fix with a behaviour note — only in `aggressive` mode or behind an option |
| 💡 | Hint only (no automatic fix) |
| W / S / I | Default severity: Warning / Suggestion / Info |

## At a glance

| ID | Category | Rule | Fix | Sev | MVP |
|---|---|---|---|---|---|
| [PTK001](#ptk001) | HTTP | Manual JSON read/deserialize → `GetFromJsonAsync` | ✅ | W | ⭐ |
| [PTK002](#ptk002) | HTTP | Manual serialize + `StringContent` → `PostAsJsonAsync` | ✅ | W | ⭐ |
| [PTK003](#ptk003) | HTTP | `new HttpClient()` per call → `IHttpClientFactory` | 💡 | W | ⭐ |
| [PTK004](#ptk004) | HTTP | `WebClient` / `HttpWebRequest` → `HttpClient` | 💡 | W | |
| [PTK005](#ptk005) | HTTP | Hand-written retry loop → resilience handler | 💡 | I | |
| [PTK010](#ptk010) | Async | `.Result` / `.Wait()` → `await` | ⚙️ | W | ⭐ |
| [PTK011](#ptk011) | Async | `async void` → `async Task` | ✅ | W | ⭐ |
| [PTK012](#ptk012) | Async | `Thread.Sleep` in async → `await Task.Delay` | ✅ | W | |
| [PTK013](#ptk013) | Async | `Task.Factory.StartNew` → `Task.Run` | ✅ | S | |
| [PTK020](#ptk020) | Guards | Null guard → `ArgumentNullException.ThrowIfNull` | ✅ | S | ⭐ |
| [PTK021](#ptk021) | Guards | String guard → `ThrowIfNullOrEmpty` / `ThrowIfNullOrWhiteSpace` | ✅ | S | ⭐ |
| [PTK022](#ptk022) | Guards | Range guard → `ArgumentOutOfRangeException.ThrowIfNegative` etc. | ✅ | S | |
| [PTK030](#ptk030) | Config | `ConfigurationManager.AppSettings` → Options pattern | 💡 | I | ⭐ |
| [PTK031](#ptk031) | Config | `ConfigurationManager.ConnectionStrings` → `GetConnectionString` | 💡 | I | |
| [PTK040](#ptk040) | WPF/MVVM | INPC boilerplate → `[ObservableProperty]` | ✅ | S | ⭐ |
| [PTK041](#ptk041) | WPF/MVVM | Hand-written commands → `[RelayCommand]` | ✅ | S | ⭐ |
| [PTK042](#ptk042) | WPF/MVVM | Custom `ViewModelBase` → `ObservableObject` | 💡 | I | |
| [PTK050](#ptk050) | JSON | Newtonsoft → `System.Text.Json` | ⚙️ | I | |
| [PTK060](#ptk060) | Data | ADO.NET reader mapping loop → Dapper / EF Core | 💡 | I | |
| [PTK061](#ptk061) | Data | Concatenated SQL → parameterized query | 💡 | W | |
| [PTK070](#ptk070) | Logging | `Console` / `Debug.WriteLine` → `ILogger` | 💡 | S | |
| [PTK071](#ptk071) | Logging | Interpolated log message → structured template | ✅ | S | |
| [PTK080](#ptk080) | Concurrency | `lock` + `Dictionary` cache → `ConcurrentDictionary` / `IMemoryCache` | 💡 | I | |
| [PTK090](#ptk090) | Language | Immutable DTO class → `record` | ⚙️ | I | |
| [PTK091](#ptk091) | Language | `DateTime.Now` in services → `TimeProvider` | 💡 | I | |

**Totals:** 25 rules · 10 MVP · 11 with automatic fixes · 3 with behaviour-note fixes · 11 hints.

---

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

## Configuring rules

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
