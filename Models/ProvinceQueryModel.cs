namespace WaterReport.Api.Models;

public sealed class ProvinceQueryModel
{
    public int ProvinceId { get; set; }
    public string ProvinceCode { get; set; } = string.Empty;
    public string ProvinceName { get; set; } = string.Empty;
    public string? Region { get; set; }
    public decimal? AreaKm2 { get; set; }
}
