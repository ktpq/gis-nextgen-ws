using WaterReport.Api.Models;

namespace WaterReport.Api.Repositories.Interfaces;

public interface IProvinceRepository
{
    Task<IReadOnlyList<ProvinceQueryModel>> GetAllProvincesAsync(CancellationToken cancellationToken);
}
