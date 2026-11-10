using System.Text.Json.Serialization;

namespace NextGenCinema.DTOs.Requests;

public class BookingQueryRequestDto {

    [JsonPropertyName("keyword")]
    public string? Keyword { get; set; }

}