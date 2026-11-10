using System.Text.Json.Serialization;

namespace NextGenCinema.Api.DTOs.Response;

public class BookingQueryResponse
{
    [JsonPropertyName("movieName")]
    public string MovieName { get; set; } = string.Empty;

    [JsonPropertyName("genre")]
    public string Genre { get; set; } = string.Empty;
}