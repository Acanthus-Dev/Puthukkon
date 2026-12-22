namespace Modern10.WebApi;

public class PortService
{
    private readonly Dictionary<int, Port> _cache = new();
    private readonly object _lock = new();

    public Port Find(int id, string country)
    {
        if (string.IsNullOrWhiteSpace(country))
        {
            throw new ArgumentException("Value cannot be null or whitespace.", nameof(country));
        }

        if (id < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(id));
        }

        lock (_lock)
        {
            if (!_cache.TryGetValue(id, out var port))
            {
                port = new Port { Id = id, Country = country, Name = "Loaded " + DateTime.Now.Year };
                _cache[id] = port;
            }

            return port;
        }
    }

    public Task<int> CountAsync()
    {
        return Task.Factory.StartNew(() => _cache.Count);
    }

    public int Count()
    {
        return CountSlowly().GetAwaiter().GetResult();
    }

    private async Task<int> CountSlowly()
    {
        var total = CountAsync().Result;
        await Task.Yield();
        return total;
    }
}
