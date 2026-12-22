using System;
using System.Configuration;
using System.Threading.Tasks;
using System.Web.Http;
using Microsoft.Extensions.Logging;

namespace Legacy472.WebApi
{
    public class PortsController : ApiController
    {
        private readonly PortRepository _repository;
        private readonly PortClient _client;
        private readonly ILogger<PortsController> _logger;

        public PortsController(PortRepository repository, PortClient client, ILogger<PortsController> logger)
        {
            _repository = repository;
            _client = client;
            _logger = logger;
        }

        public Port Get(int id)
        {
            _logger.LogInformation($"Loading port {id}");
            return _repository.Find(id);
        }

        public async Task<Port> GetRemote(int id)
        {
            Console.WriteLine("Loading remote port");
            var port = await _client.GetAsync(id);
            Audit(port);
            return port;
        }

        private async void Audit(Port port)
        {
            await Task.Delay(int.Parse(ConfigurationManager.AppSettings["AuditDelay"] ?? "0"));
            _logger.LogInformation("Loaded " + port.Name + " at " + DateTime.Now);
        }
    }
}
