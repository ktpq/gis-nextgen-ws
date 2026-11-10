// using System.Text.Json.Serializatio
using Microsoft.AspNetCore.Mvc;

namespace NextGenCinema.DTOs.Request;

public class BookingQueryRequestDto {
    [FromQuery(Name = "keyword")]
    public string Keyword { get; set; }
}