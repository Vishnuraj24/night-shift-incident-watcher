using Microsoft.AspNetCore.Mvc;
using WatcherApi.Services;

namespace WatcherApi.Controllers;

[ApiController]
[Route("api/incidents")]
public class IncidentsController : ControllerBase
{
    private readonly IIncidentsService _incidentsService;

    public IncidentsController(IIncidentsService incidentsService)
    {
        _incidentsService = incidentsService;
    }

    [HttpGet]
    public IActionResult GetIncidents()
    {
        var incidents = _incidentsService.GetIncidents();
        return Ok(incidents);
    }
}
