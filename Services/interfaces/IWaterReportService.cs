using WaterReport.Api.DTOs.Request;
using WaterReport.Api.DTOs.Response;

namespace WaterReport.Api.Services.Interfaces;

public interface IWaterReportService
{
    Task<IReadOnlyList<WaterReportQueryResponseDto>> GetAllWaterReportsAsync(CancellationToken cancellationToken);
    Task<IReadOnlyList<WaterReportQueryResponseDto>> SearchWaterReportsAsync(
        string? keyword,
        int? provinceId,
        int? categoryId,
        string? status,
        CancellationToken cancellationToken);
    Task<WaterReportCreateResponseDto> CreateWaterReportAsync(
        WaterReportCreateRequestDto request,
        CancellationToken cancellationToken);
    Task<WaterReportUpdateResponseDto?> UpdateWaterReportAsync(
        int reportId,
        WaterReportUpdateRequestDto request,
        CancellationToken cancellationToken);
    Task<bool> DeleteWaterReportByIdAsync(int reportId, CancellationToken cancellationToken);
}
