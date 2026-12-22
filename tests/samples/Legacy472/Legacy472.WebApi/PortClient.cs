using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace Legacy472.WebApi
{
    public class PortClient
    {
        private readonly HttpClient _client;

        public PortClient(HttpClient client)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
        }

        public async Task<Port> GetAsync(int id)
        {
            var response = await _client.GetAsync("ports/" + id);
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync();
            var port = JsonConvert.DeserializeObject<Port>(json);
            return port;
        }

        public async Task<HttpStatusCode> CreateAsync(Port port)
        {
            PortValidator.Validate(port);
            var json = JsonConvert.SerializeObject(port);
            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _client.PostAsync("ports", content);
            return response.StatusCode;
        }

        public Port GetBlocking(int id)
        {
            return GetAsync(id).Result;
        }

        public async Task<Port> GetWithRetryAsync(int id)
        {
            for (var attempt = 0; attempt < 3; attempt++)
            {
                try
                {
                    var response = await _client.GetAsync("ports/" + id);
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

        public static async Task<string> DownloadAsync(string url)
        {
            using (var client = new HttpClient())
            {
                return await client.GetStringAsync(url);
            }
        }

        public static string DownloadOld(string url)
        {
            using (var client = new WebClient())
            {
                return client.DownloadString(url);
            }
        }
    }
}
