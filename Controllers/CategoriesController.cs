using Microsoft.AspNetCore.Mvc;
using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Controllers;

[ApiController]
[Route("api/categories")]
public sealed class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;

    public CategoriesController(ICategoryService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CategoryQueryResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<CategoryQueryResponseDto>>> GetAllCategoriesAsync(
        CancellationToken cancellationToken)
    {
        var categories = await _service.GetAllCategoriesAsync(cancellationToken);
        return Ok(categories);
    }
}
