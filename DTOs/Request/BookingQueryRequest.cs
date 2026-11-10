using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;

namespace NextGenCinema.Api.DTOs.Request;

public class BookingQueryRequest
{
    [Required]
    // [JsonPropertyName("keyword")]
    [FromQuery(Name = "keyword")]
    public string? Keyword { get; set; } = string.Empty;
}