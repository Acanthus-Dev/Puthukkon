using System.Text;
using Newtonsoft.Json;
using System.Net;

namespace Modern10.WebApi;

public class PortClient
{
    private readonly HttpClient _client;

    public PortClient(HttpClient client)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
    }

    public async Task<Port> GetAsync(int id)
    {
        // Load the port first.
        var response = await _client.GetAsync($"ports/{id}");
        response.EnsureSuccessStatusCode();
        var json = await response.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<Port>(json);
    }

    public async Task<HttpStatusCode> CreateAsync(Port port, CancellationToken cancellationToken = default)
    {
        if (port == null)
        {
            throw new ArgumentNullException(nameof(port));
        }

        var json = System.Text.Json.JsonSerializer.Serialize(port);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _client.PostAsync("ports", content, cancellationToken);
        return response.StatusCode;
    }

    public async Task<Port> GetWithRetryAsync(int id)
    {
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                var response = await _client.GetAsync($"ports/{id}");
                if (response.IsSuccessStatusCode)
                {
                    return JsonConvert.DeserializeObject<Port>(await response.Content.ReadAsStringAsync());
                }
            }
            catch (HttpRequestException)
            {
                Thread.Sleep(10);
            }
        }

        return null;
    }
}
