using Microsoft.AspNetCore.Mvc;
using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Controllers;

[ApiController]
[Route("api/provinces")]
public sealed class ProvincesController : ControllerBase
{
    private readonly IProvinceService _service;

    public ProvincesController(IProvinceService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ProvinceQueryResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ProvinceQueryResponseDto>>> GetAllProvincesAsync(
        CancellationToken cancellationToken)
    {
        var provinces = await _service.GetAllProvincesAsync(cancellationToken);
        return Ok(provinces);
    }
}
