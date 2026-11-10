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

    // GET api/cinema/booking/query?keyword=xxx
    // Controller ทำหน้าที่แค่รับ request -> เรียก Service -> ส่ง response กลับ (ไม่เขียน logic/SQL ที่นี่)
    // [FromQuery] = อ่านค่าจาก query string แล้ว bind เข้า BookingParameter
    // ActionResult<T> = ระบุชนิดข้อมูลที่ส่งกลับ ทำให้ Swagger แสดง schema ได้ถูกต้อง
    [HttpGet("booking/query")]
    public async Task<ActionResult<List<BookingResponse>>> QueryBooking([FromQuery] BookingParameter param)
    {
        var result = await _bookingService.QueryBookingAsync(param);
        return Ok(result);
    }
}

