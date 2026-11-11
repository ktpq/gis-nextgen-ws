using WaterReport.Api.DTOs.Response;

namespace WaterReport.Api.Services.Interfaces;

public interface IProvinceService
{
    Task<IReadOnlyList<ProvinceQueryResponseDto>> GetAllProvincesAsync(CancellationToken cancellationToken);
}
