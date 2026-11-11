using WaterReport.Api.Models;

namespace WaterReport.Api.Repositories.Interfaces;

public interface IWaterReportRepository
{
    Task<IReadOnlyList<WaterReportQueryModel>> GetAllWaterReportsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<WaterReportQueryModel>> SearchWaterReportsAsync(
        string? keyword,
        int? provinceId,
        int? categoryId,
        string? status,
        CancellationToken cancellationToken);
    Task<int> CreateWaterReportAsync(WaterReportCreateModel report, CancellationToken cancellationToken);
    Task<WaterReportUpdateModel?> UpdateWaterReportAsync(
        WaterReportUpdateModel report,
        CancellationToken cancellationToken);
    Task<bool> DeleteWaterReportByIdAsync(int reportId, CancellationToken cancellationToken);
}
