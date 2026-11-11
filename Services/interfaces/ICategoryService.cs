using WaterReport.Api.DTOs.Response;

namespace WaterReport.Api.Services.Interfaces;

public interface ICategoryService
{
    Task<IReadOnlyList<CategoryQueryResponseDto>> GetAllCategoriesAsync(CancellationToken cancellationToken);
}
