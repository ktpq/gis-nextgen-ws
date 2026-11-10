using System.Text.Json.Serialization;

namespace NextGenCinema.Repositories.Models;
public class BookingQueryModel {
    [JsonPropertyName("TITLE_NAME")]
    public string MovieName { get; set; }

    [JsonPropertyName("GENRE")]
    public string Genre { get; set; }
}