using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WaterReport.Api.DTOs.Request;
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
    [ProducesResponseType(typeof(IReadOnlyList<WaterReportQueryResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WaterReportQueryResponseDto>>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        var reports = await _service.GetAllWaterReportsAsync(cancellationToken);
        return Ok(reports);
    }

    [HttpGet("search")]
    [ProducesResponseType(typeof(IReadOnlyList<WaterReportQueryResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<WaterReportQueryResponseDto>>> SearchWaterReportsAsync(
        [FromQuery] string? keyword,
        [FromQuery, Range(1, int.MaxValue)] int? provinceId,
        [FromQuery, Range(1, int.MaxValue)] int? categoryId,
        [FromQuery] string? status,
        CancellationToken cancellationToken)
    {
        var reports = await _service.SearchWaterReportsAsync(
            keyword, provinceId, categoryId, status, cancellationToken);
        return Ok(reports);
    }

    [HttpPost]
    [ProducesResponseType(typeof(WaterReportCreateResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<WaterReportCreateResponseDto>> CreateWaterReportAsync(
        [FromBody] WaterReportCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var createdReport = await _service.CreateWaterReportAsync(request, cancellationToken);
            return StatusCode(StatusCodes.Status201Created, createdReport);
        }
        catch (ArgumentException exception)
        {
            return Problem(detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpPut("{reportId:int}")]
    [ProducesResponseType(typeof(WaterReportUpdateResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<WaterReportUpdateResponseDto>> UpdateWaterReportAsync(
        [FromRoute, Range(1, int.MaxValue)] int reportId,
        [FromBody] WaterReportUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        try
        {
            var updatedReport = await _service.UpdateWaterReportAsync(reportId, request, cancellationToken);
            return updatedReport is null ? NotFound() : Ok(updatedReport);
        }
        catch (ArgumentException exception)
        {
            return Problem(detail: exception.Message, statusCode: StatusCodes.Status400BadRequest);
        }
    }

    [HttpDelete("{reportId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteWaterReportByIdAsync(
        [FromRoute, Range(1, int.MaxValue)] int reportId,
        CancellationToken cancellationToken)
    {
        var deleted = await _service.DeleteWaterReportByIdAsync(reportId, cancellationToken);
        return deleted ? NoContent() : NotFound();
    }
}
