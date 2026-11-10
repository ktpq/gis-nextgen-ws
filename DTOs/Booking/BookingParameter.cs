using Newtonsoft.Json;

namespace NextGenCinema.Api.DTOs;

public class BookingParameter
{
    [JsonProperty("keyword")]
    public string keyword { set; get; } = string.Empty;

}