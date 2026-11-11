namespace WaterReport.Api.DTOs.Response;

public sealed class WaterReportUpdateResponseDto
{
    public int ReportId { get; init; }
    public int ProvinceId { get; init; }
    public int CategoryId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public decimal WaterLevelCentimeters { get; init; }
    public string Status { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
    public DateTime? UpdatedAt { get; init; }
}
