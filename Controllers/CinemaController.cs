using Microsoft.AspNetCore.Mvc;
using NextGenCinema.DTOs.Responses;
using NextGenCinema.DTOs.Request;
using NextGenCinema.Service.interfaces;

namespace NextGenCinema.Api.Controllers;

[ApiController]
[Route("api/cinema")]
public class CinemaController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public CinemaController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    [HttpGet("booking")]
    public async Task<ActionResult<IEnumerable<BookingQueryResponseDto>>> GetBooking([FromQuery] BookingQueryRequestDto request)
    {
        try
        {
            var bookings = await _bookingService.BookingQueryAsync(request);
            return Ok(bookings);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
            return Problem(title: "เกิดข้อผิดพลาดในการค้นหาการจอง", statusCode: 500);
        }
    }
}

