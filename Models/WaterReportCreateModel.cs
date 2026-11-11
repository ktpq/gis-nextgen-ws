namespace WaterReport.Api.Models;

public sealed class WaterReportCreateModel
{
    public int ProvinceId { get; init; }
    public int CategoryId { get; init; }
    public string Title { get; init; } = string.Empty;
    public string? Description { get; init; }
    public decimal Latitude { get; init; }
    public decimal Longitude { get; init; }
    public decimal WaterLevelCentimeters { get; init; }
}
