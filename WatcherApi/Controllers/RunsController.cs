using Microsoft.AspNetCore.Mvc;
using WatcherApi.Services;

namespace WatcherApi.Controllers;

[ApiController]
[Route("api/runs")]
public class RunsController : ControllerBase
{
    private readonly ICheckpointService _checkpointService;

    public RunsController(ICheckpointService checkpointService)
    {
        _checkpointService = checkpointService;
    }

    [HttpGet("checkpoint")]
    public async Task<IActionResult> GetCheckpoint()
    {
        var checkpoint = await _checkpointService.LoadCheckpointAsync();
        return Ok(checkpoint);
    }

    [HttpGet("resume-status")]
    public async Task<IActionResult> GetResumeStatus()
    {
        var checkpoint = await _checkpointService.LoadCheckpointAsync();
        return Ok(new
        {
            Status = checkpoint.Status,
            LastUpdated = checkpoint.LastUpdated,
            LastOffset = checkpoint.LastProcessedLogOffset,
            TotalProcessed = checkpoint.TotalIncidentsProcessed
        });
    }

    [HttpPost("resume")]
    public async Task<IActionResult> ResumeRun()
    {
        var checkpoint = await _checkpointService.LoadCheckpointAsync();
        checkpoint.Status = "Resumed";
        await _checkpointService.SaveCheckpointAsync(checkpoint);
        return Ok(new { message = "Run resumed successfully", checkpoint });
    }
}
