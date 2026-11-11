namespace WaterReport.Api.DTOs.Response;

public sealed class CategoryQueryResponseDto
{
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
