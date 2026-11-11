using WaterReport.Api.DTOs.Request;
using WaterReport.Api.DTOs.Response;
using WaterReport.Api.Models;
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

    public async Task<IReadOnlyList<WaterReportQueryResponseDto>> GetAllWaterReportsAsync(CancellationToken cancellationToken)
    {
        var reports = await _repository.GetAllWaterReportsAsync(cancellationToken);

        return reports.Select(report => new WaterReportQueryResponseDto
        {
            ReportId = report.ReportId,
            ProvinceId = report.ProvinceId,
            CategoryId = report.CategoryId,
            Title = report.Title,
            Description = report.Description,
            ProvinceCode = report.ProvinceCode,
            ProvinceName = report.ProvinceName,
            Region = report.Region,
            CategoryName = report.CategoryName,
            Latitude = report.Latitude,
            Longitude = report.Longitude,
            WaterLevelCentimeters = report.WaterLevelCentimeters,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        }).ToList();
    }

    public async Task<IReadOnlyList<WaterReportQueryResponseDto>> SearchWaterReportsAsync(
        string? keyword,
        int? provinceId,
        int? categoryId,
        string? status,
        CancellationToken cancellationToken)
    {
        var reports = await _repository.SearchWaterReportsAsync(
            keyword?.Trim(), provinceId, categoryId, status?.Trim(), cancellationToken);

        return reports.Select(report => new WaterReportQueryResponseDto
        {
            ReportId = report.ReportId,
            ProvinceId = report.ProvinceId,
            CategoryId = report.CategoryId,
            Title = report.Title,
            Description = report.Description,
            ProvinceCode = report.ProvinceCode,
            ProvinceName = report.ProvinceName,
            Region = report.Region,
            CategoryName = report.CategoryName,
            Latitude = report.Latitude,
            Longitude = report.Longitude,
            WaterLevelCentimeters = report.WaterLevelCentimeters,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        }).ToList();
    }

    public async Task<WaterReportCreateResponseDto> CreateWaterReportAsync(
        WaterReportCreateRequestDto request,
        CancellationToken cancellationToken)
    {
        var report = new WaterReportCreateModel
        {
            ProvinceId = request.ProvinceId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Latitude = request.Latitude ?? throw new ArgumentException("Latitude is required.", nameof(request)),
            Longitude = request.Longitude ?? throw new ArgumentException("Longitude is required.", nameof(request)),
            WaterLevelCentimeters = request.WaterLevelCentimeters
                ?? throw new ArgumentException("Water level is required.", nameof(request))
        };

        var reportId = await _repository.CreateWaterReportAsync(report, cancellationToken);
        return new WaterReportCreateResponseDto { ReportId = reportId };
    }

    public async Task<WaterReportUpdateResponseDto?> UpdateWaterReportAsync(
        int reportId,
        WaterReportUpdateRequestDto request,
        CancellationToken cancellationToken)
    {
        var report = new WaterReportUpdateModel
        {
            ReportId = reportId,
            ProvinceId = request.ProvinceId,
            CategoryId = request.CategoryId,
            Title = request.Title.Trim(),
            Description = request.Description,
            Latitude = request.Latitude ?? throw new ArgumentException("Latitude is required.", nameof(request)),
            Longitude = request.Longitude ?? throw new ArgumentException("Longitude is required.", nameof(request)),
            WaterLevelCentimeters = request.WaterLevelCentimeters
                ?? throw new ArgumentException("Water level is required.", nameof(request)),
            Status = request.Status
        };

        var updated = await _repository.UpdateWaterReportAsync(report, cancellationToken);
        if (updated is null)
        {
            return null;
        }

        return new WaterReportUpdateResponseDto
        {
            ReportId = updated.ReportId,
            ProvinceId = updated.ProvinceId,
            CategoryId = updated.CategoryId,
            Title = updated.Title,
            Description = updated.Description,
            Latitude = updated.Latitude,
            Longitude = updated.Longitude,
            WaterLevelCentimeters = updated.WaterLevelCentimeters,
            Status = updated.Status,
            CreatedAt = updated.CreatedAt,
            UpdatedAt = updated.UpdatedAt
        };
    }

    public Task<bool> DeleteWaterReportByIdAsync(int reportId, CancellationToken cancellationToken)
    {
        return _repository.DeleteWaterReportByIdAsync(reportId, cancellationToken);
    }
}
