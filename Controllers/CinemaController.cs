using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace NextGenCinema.Api.Controllers;

using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Requests;
using NextGenCinema.Services;
using NextGenCinema.Services.interfaces;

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

    [HttpGet("booking")]
    public async Task<BookingQueryResponseDto> GetBooking([FromQuery] BookingQueryRequestDto request)
    {
        
        try
        {
            return await _bookingService.BookingQueryAsync(request);
            
        }
        catch (Exception ex)
        {
            return new BookingQueryResponseDto{ MoiveName = "", Genre = ""};
        }
    }
}

