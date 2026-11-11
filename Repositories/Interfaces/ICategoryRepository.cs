using WaterReport.Api.Models;

namespace WaterReport.Api.Repositories.Interfaces;

public interface ICategoryRepository
{
    Task<IReadOnlyList<CategoryQueryModel>> GetAllCategoriesAsync(CancellationToken cancellationToken);
}
