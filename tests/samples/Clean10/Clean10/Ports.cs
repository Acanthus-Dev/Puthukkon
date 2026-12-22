using System.Collections.Concurrent;
using System.Net;
using Microsoft.Extensions.Options;

namespace Clean10;

public sealed record Port(int Id, string Name, string Country);

public sealed class PortOptions
{
    public string DefaultCountry { get; set; } = "NL";
}

public sealed class PortClient(HttpClient client)
{
    public Task<Port?> GetAsync(int id, CancellationToken cancellationToken) =>
        client.GetFromJsonAsync<Port>($"ports/{id}", cancellationToken);

    public async Task<HttpStatusCode> CreateAsync(Port port, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(port);
        using var response = await client.PostAsJsonAsync("ports", port, cancellationToken);
        return response.StatusCode;
    }

    // The body is needed as text, so this is not a candidate for ReadFromJsonAsync.
    public async Task<(string Raw, Port? Port)> GetRawAsync(int id, CancellationToken cancellationToken)
    {
        using var response = await client.GetAsync($"ports/{id}", cancellationToken);
        response.EnsureSuccessStatusCode();
        var raw = await response.Content.ReadAsStringAsync(cancellationToken);
        return (raw, System.Text.Json.JsonSerializer.Deserialize<Port>(raw));
    }
}

public sealed partial class PortService(PortClient client, IOptions<PortOptions> options, TimeProvider time, ILogger<PortService> logger)
{
    private readonly ConcurrentDictionary<int, Port> _ports = new();

    public async Task<Port> FindAsync(int id, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);
        if (_ports.TryGetValue(id, out var known))
            return known;

        logger.LogInformation("Loading port {Id} at {Time}", id, time.GetUtcNow());
        var port = await client.GetAsync(id, cancellationToken) ?? new Port(id, "Unknown", options.Value.DefaultCountry);
        LogLoaded(port.Name);
        return _ports.GetOrAdd(id, port);
    }

    public async Task WaitAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMilliseconds(1), time, cancellationToken);
        var work = Task.Run(() => _ports.Count, cancellationToken);
        await Task.WhenAll(work);

        // Completed for certain, so reading Result does not block.
        LogLoaded(work.Result.ToString());
    }

    [LoggerMessage(LogLevel.Debug, "Loaded {Name}")]
    private partial void LogLoaded(string name);
}
