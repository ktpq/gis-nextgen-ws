using WaterReport.Api.DTOs.Response;

namespace WaterReport.Api.Services.Interfaces;

public interface IWaterReportService
{
    Task<IReadOnlyList<WaterReportResponseDto>> GetAllWaterReportsAsync(CancellationToken cancellationToken);
}
