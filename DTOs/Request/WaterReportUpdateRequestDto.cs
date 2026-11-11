using System.ComponentModel.DataAnnotations;

namespace WaterReport.Api.DTOs.Request;

public sealed class WaterReportUpdateRequestDto : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int ProvinceId { get; init; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; init; }

    [Required]
    [StringLength(100)]
    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    [Required]
    [Range(typeof(decimal), "-90", "90")]
    public decimal? Latitude { get; init; }

    [Required]
    [Range(typeof(decimal), "-180", "180")]
    public decimal? Longitude { get; init; }

    [Required]
    [Range(typeof(decimal), "-99999999.99", "99999999.99")]
    public decimal? WaterLevelCentimeters { get; init; }

    [Required]
    [RegularExpression("^(Pending|InProgress|Resolved)$")]
    public string Status { get; init; } = string.Empty;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Title))
        {
            yield return new ValidationResult(
                "Title must contain non-whitespace characters.",
                [nameof(Title)]);
        }

        if (WaterLevelCentimeters is decimal waterLevel && decimal.Round(waterLevel, 2) != waterLevel)
        {
            yield return new ValidationResult(
                "Water level must have at most two decimal places.",
                [nameof(WaterLevelCentimeters)]);
        }
    }
}
