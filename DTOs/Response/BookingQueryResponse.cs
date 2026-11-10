using System.Text.Json.Serialization;

namespace NextGenCinema.DTOs.Responses;

public class BookingQueryResponseDto {
    [JsonPropertyName("movieName")]
    public string MovieName { get; set; }
    [JsonPropertyName("genre")]
    public string Genre { get; set; }
}