using System.Text.Json.Serialization;

namespace NextGenCinema.DTOs.Responses;

public class BookingQueryResponseDto {

    [JsonPropertyName("customerName")]
    public string CustomerName { get; set; }

    [JsonPropertyName("movieName")]
    public string TitleName { get; set; }

    [JsonPropertyName("genre")]
    public string Genre { get; set; }


}