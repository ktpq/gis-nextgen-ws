using Microsoft.AspNetCore.Mvc;
using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Controllers;

[ApiController]
[Route("api/water-reports")]
public class WaterReportsController : ControllerBase
{
    private readonly IWaterReportService _service;

    public WaterReportsController(IWaterReportService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<WaterReportResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WaterReportResponseDto>>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        var reports = await _service.GetAllWaterReportsAsync(cancellationToken);
        return Ok(reports);
    }
}
