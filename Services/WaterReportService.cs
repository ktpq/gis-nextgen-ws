using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Repositories.Interfaces;
using WaterReport.Api.Services.Interfaces;

namespace WaterReport.Api.Services;

public class WaterReportService : IWaterReportService
{
    private readonly IWaterReportRepository _repository;

    public WaterReportService(IWaterReportRepository repository)
    {
        _repository = repository;
    }

    public async Task<IReadOnlyList<WaterReportResponseDto>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        var reports = await _repository.GetAllWaterReportsAsync(cancellationToken);

        return reports.Select(report => new WaterReportResponseDto
        {
            ReportId = report.ReportId,
            Title = report.Title,
            Description = report.Description,
            ProvinceCode = report.ProvinceCode,
            ProvinceName = report.ProvinceName,
            Region = report.Region,
            CategoryName = report.CategoryName,
            Latitude = report.Latitude,
            Longitude = report.Longitude,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        }).ToList();
    }
}
