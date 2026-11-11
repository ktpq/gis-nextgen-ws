using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Repositories.Interfaces;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Services;

public sealed class ProvinceService : IProvinceService
{
    private readonly IProvinceRepository _repository;

    public ProvinceService(IProvinceRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<ProvinceQueryResponseDto>> GetAllProvincesAsync(CancellationToken cancellationToken)
    {
        var provinces = await _repository.GetAllProvincesAsync(cancellationToken);
        return provinces.Select(province => new ProvinceQueryResponseDto
        {
            ProvinceId = province.ProvinceId,
            ProvinceCode = province.ProvinceCode,
            ProvinceName = province.ProvinceName,
            Region = province.Region,
            AreaKm2 = province.AreaKm2
        }).ToList();
    }
}
