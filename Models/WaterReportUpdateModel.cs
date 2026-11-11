namespace WaterReport.Api.Models;

public sealed class WaterReportUpdateModel
{
    public int ReportId { get; set; }
    public int ProvinceId { get; set; }
    public int CategoryId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal Latitude { get; set; }
    public decimal Longitude { get; set; }
    public decimal WaterLevelCentimeters { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
