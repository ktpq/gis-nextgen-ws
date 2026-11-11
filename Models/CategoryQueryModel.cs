namespace WaterReport.Api.Models;

public sealed class CategoryQueryModel
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
