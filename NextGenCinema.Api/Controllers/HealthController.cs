using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace NextGenCinema.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class HealthController : ControllerBase
{
    private readonly IConfiguration _config;

    public HealthController(IConfiguration config)
    {
        _config = config;
    }

    [HttpGet("ping-db")]
    public async Task<IActionResult> PingDatabase()
    {
        try
        {
            var connStr = _config.GetConnectionString("DefaultDb");
            using var conn = new SqlConnection(connStr);
            await conn.OpenAsync();
            return Ok(new { status = "Success", message = "เชื่อมต่อฐานข้อมูล NextGenCinemaDb สำเร็จ พร้อมเริ่มทำ Workshop!" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }
}

