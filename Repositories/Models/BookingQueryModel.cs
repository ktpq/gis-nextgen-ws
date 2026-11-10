using System.Text.Json.Serialization;

namespace NextGenCinema.Repositories.Models;
public class BookingQueryModel {

    [JsonPropertyName("CUSTOMER_NAME")]
    public string CustomerName { get; set; }
    
    [JsonPropertyName("TITLE_NAME")]
    public string TitleName { get; set; }

    [JsonPropertyName("GENRE")]
    public string Genre { get; set; }
}