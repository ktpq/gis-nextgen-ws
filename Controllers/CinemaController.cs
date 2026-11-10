using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using NextGenCinema.Api.DTOs;
using NextGenCinema.Api.Services;

namespace NextGenCinema.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CinemaController : ControllerBase
{
    private readonly IConfiguration _config;
    private readonly IBookingService _bookingService;

    public CinemaController(IConfiguration config, IBookingService bookingService)
    {
        _config = config;
        _bookingService = bookingService;
    }

    [HttpGet("booking/query")]
    public async Task<ActionResult<List<BookingResponse>>> QueryBooking([FromQuery] BookingParameter param)
    {
        var result = await _bookingService.QueryBookingAsync(param);
        return Ok(result);
    }
}

