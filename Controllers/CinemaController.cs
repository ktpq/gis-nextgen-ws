using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using NextGenCinema.Api.DTOs.Request;
using NextGenCinema.Api.DTOs.Response;
using NextGenCinema.Service.interfaces;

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

    [HttpGet("booking")]
    public async Task<List<BookingQueryResponse>> GetBooking([FromQuery] BookingQueryRequest request)
    {
        // try
        // {
            // Console.WriteLine($"Keyword: {request.Keyword}");

            // var connStr = _config.GetConnectionString("DefaultDb");
            // using var conn = new SqlConnection(connStr);
            // await conn.OpenAsync();

            return await _bookingService.BookingQueryAsync(request);
        // }
        // catch (Exception)
        // {
        //     return new BookingQueryResponse{ MovieName = "",Genre = "" };
        // }
    }
}
