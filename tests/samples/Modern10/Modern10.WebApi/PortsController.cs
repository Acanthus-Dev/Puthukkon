using Microsoft.AspNetCore.Mvc;

namespace Modern10.WebApi;

[ApiController]
[Route("ports")]
public class PortsController : ControllerBase
{
    private readonly PortService _service;
    private readonly ILogger<PortsController> _logger;

    public PortsController(PortService service, ILogger<PortsController> logger)
    {
        _service = service ?? throw new ArgumentNullException(nameof(service));
        _logger = logger;
    }

    [HttpGet("{id:int}")]
    public Port Get(int id, string country)
    {
        _logger.LogInformation($"Loading port {id} in {country}");
        Notify(id);
        return _service.Find(id, country);
    }

    private async void Notify(int id)
    {
        await Task.Delay(1);
        _logger.LogDebug("Loaded " + id);
    }
}
