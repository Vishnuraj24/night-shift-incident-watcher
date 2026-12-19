using Microsoft.AspNetCore.Mvc;
using TargetApi.Services;

namespace TargetApi.Controllers;

[ApiController]
[Route("api/reports")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService)
    {
        _reportService = reportService;
    }

    [HttpGet("parse")]
    public IActionResult ParseReport([FromQuery] string? date = "invalid")
    {
        var parsedDate = _reportService.ParseReport(date);
        return Ok(new { ParsedDate = parsedDate });
    }
}
