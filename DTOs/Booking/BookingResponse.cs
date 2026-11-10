using Newtonsoft.Json;

namespace NextGenCinema.Api.DTOs;

public class BookingResponse
{
    [JsonProperty("movieName")]
    public string MovieName { set; get; } = string.Empty;

    [JsonProperty("genere")]
    public string Genre { set; get; } = string.Empty;
}