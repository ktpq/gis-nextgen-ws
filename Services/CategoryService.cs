using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Repositories.Interfaces;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _repository;

    public CategoryService(ICategoryRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<CategoryQueryResponseDto>> GetAllCategoriesAsync(CancellationToken cancellationToken)
    {
        var categories = await _repository.GetAllCategoriesAsync(cancellationToken);
        return categories.Select(category => new CategoryQueryResponseDto
        {
            CategoryId = category.CategoryId,
            CategoryName = category.CategoryName,
            Description = category.Description
        }).ToList();
    }
}
