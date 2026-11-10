using WaterReport.Api.Models;

namespace WaterReport.Api.Repositories.Interfaces;

public interface IWaterReportRepository
{
    Task<IReadOnlyList<WaterReportModel>> GetAllWaterReportsAsync(CancellationToken cancellationToken);
}
