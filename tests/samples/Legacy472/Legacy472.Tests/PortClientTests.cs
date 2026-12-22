using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Legacy472.WebApi;
using Xunit;

namespace Legacy472.Tests
{
    public class PortClientTests
    {
        [Fact]
        public async Task Get_reads_the_port()
        {
            var handler = new StubHandler("{\"Id\":7,\"Name\":\"Rotterdam\",\"Country\":\"NL\"}");

            var port = await Create(handler).GetAsync(7);

            Assert.Equal("Rotterdam", port.Name);
            Assert.Equal("http://localhost/ports/7", handler.Requests[0]);
        }

        [Fact]
        public async Task Create_sends_the_same_json_as_before()
        {
            var handler = new StubHandler("");

            await Create(handler).CreateAsync(new Port { Id = 1, Name = "Oslo", Country = "NO" });

            Assert.Equal("{\"Id\":1,\"Name\":\"Oslo\",\"Country\":\"NO\"}", handler.Body);
        }

        [Fact]
        public async Task Create_rejects_null()
        {
            await Assert.ThrowsAsync<ArgumentNullException>(() => Create(new StubHandler("")).CreateAsync(null));
        }

        [Fact]
        public async Task Retry_gives_up_after_three_attempts()
        {
            var handler = new StubHandler("") { Status = HttpStatusCode.InternalServerError };

            Assert.Null(await Create(handler).GetWithRetryAsync(1));
            Assert.Equal(3, handler.Requests.Count);
        }

        private static PortClient Create(HttpMessageHandler handler)
        {
            return new PortClient(new HttpClient(handler) { BaseAddress = new Uri("http://localhost/") });
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly string _response;

            public StubHandler(string response)
            {
                _response = response;
            }

            public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;

            public string Body { get; private set; }

            public List<string> Requests { get; } = new List<string>();

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                Requests.Add(request.RequestUri.ToString());
                if (request.Content != null)
                {
                    Body = await request.Content.ReadAsStringAsync();
                }

                return new HttpResponseMessage(Status) { Content = new StringContent(_response, Encoding.UTF8, "application/json") };
            }
        }
    }
}
