using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoadReport.Api.DTOs;
using RoadReport.Api.Services;

namespace RoadReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;
    private readonly IConfiguration _config;
    private readonly IWebHostEnvironment _env;

    public AuthController(IAuthService authService, IConfiguration config, IWebHostEnvironment env)
    {
        _authService = authService;
        _config = config;
        _env = env;
    }

    private string CookieName => _config["Jwt:CookieName"] ?? "access_token";

    // ตัวเลือกของ cookie ต้องเหมือนกันเป๊ะทั้งตอน set และตอนลบ
    // ไม่งั้นเบราว์เซอร์จะมองว่าเป็นคนละใบและลบไม่ออก เลยรวมไว้ที่เดียว
    private CookieOptions BuildCookieOptions(DateTime? expiresAt)
    {
        return new CookieOptions
        {
            // JavaScript อ่านไม่ได้ = XSS ขโมย token ไปไม่ได้
            HttpOnly = true,

            // Secure = true บังคับว่าจะส่ง cookie ผ่าน https เท่านั้น
            // ถ้าเปิดตลอดเวลา ตอน dev ที่รันบน http://localhost เบราว์เซอร์จะไม่ส่ง cookie กลับมาเลย
            // และจะ debug ยากมากเพราะไม่มี error อะไรขึ้นให้เห็น แค่เงียบ ๆ แล้วได้ 401
            Secure = !_env.IsDevelopment(),

            // Strict = เบราว์เซอร์จะไม่แนบ cookie ไปกับ request ที่มาจากเว็บอื่น
            // เป็นด่านกัน CSRF ด่านหลักของเรา (ดูหมายเหตุเรื่อง CSRF ท้ายไฟล์)
            SameSite = SameSiteMode.Strict,

            Path = "/",
            Expires = expiresAt
        };
    }

    // POST api/auth/register
    // DataAnnotations ใน RegisterParameter ทำงานอัตโนมัติเพราะ class นี้ติด [ApiController]
    // ถ้าข้อมูลไม่ผ่าน จะตอบ 400 ตั้งแต่ก่อนเข้า method นี้
    [HttpPost("register")]
    public async Task<ActionResult<RegisterResponse>> Register([FromBody] RegisterParameter param)
    {
        try
        {
            var result = await _authService.RegisterAsync(param);

            if (result is null)
            {
                return BadRequest(new { status = "Failed", message = "ไม่สามารถสมัครสมาชิกได้" });
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            // ข้อความมาจาก PO_STATUS_MSG ของ SP เช่น "อีเมลนี้ถูกใช้งานแล้ว"
            // ซึ่งเขียนมาให้ผู้ใช้อ่านได้อยู่แล้ว ส่วน PO_ERROR_DETAIL ไม่ถูกส่งออกไป
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/auth/login
    // สำเร็จแล้ว token จะถูกฝังใน httpOnly cookie ไม่ได้อยู่ใน response body
    // client ไม่ต้องเก็บ token เองและไม่ต้องแนบ header อะไรใน request ถัดไป
    // เบราว์เซอร์จะส่ง cookie กลับมาให้เองอัตโนมัติ (ฝั่ง fetch ต้องใส่ credentials: 'include')
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginParameter param)
    {
        try
        {
            var result = await _authService.LoginAsync(param);

            if (result is null)
            {
                // ข้อความเดียวกันหมดไม่ว่าจะไม่พบอีเมล รหัสผิด หรือบัญชีถูกระงับ
                return Unauthorized(new { status = "Failed", message = "อีเมลหรือรหัสผ่านไม่ถูกต้อง" });
            }

            Response.Cookies.Append(CookieName, result.AccessToken, BuildCookieOptions(result.ExpiresAt));

            // result.AccessToken ติด [JsonIgnore] ไว้ เลยไม่หลุดออกไปใน body
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/auth/logout
    // ไม่ติด [Authorize] เพราะถ้า token หมดอายุไปแล้วก็ยังควรลบ cookie ที่ค้างอยู่ได้
    //
    // ข้อจำกัดที่ต้องรู้: นี่คือการลบ cookie ในเบราว์เซอร์เท่านั้น
    // ตัว JWT ที่ออกไปแล้วยังใช้งานได้จนกว่าจะถึงเวลา exp ถ้ามีใครก๊อปปี้ค่า token ออกไปก่อน
    // จะตัดสิทธิ์ได้ทันทีจริง ๆ ต้องทำ refresh token + เก็บรายการ token ที่ถูกเพิกถอนไว้ในฐานข้อมูล
    [HttpPost("logout")]
    public IActionResult Logout()
    {
        Response.Cookies.Delete(CookieName, BuildCookieOptions(null));

        return Ok(new { status = "Success", message = "ออกจากระบบแล้ว" });
    }

    // GET api/auth/me
    // ใช้พิสูจน์ว่า token ที่ออกไปใช้งานได้จริงและ claim ถูกอ่านกลับมาถูกต้อง
    // ไม่แตะ DB เลย ข้อมูลทั้งหมดมาจาก claim ใน token
    [HttpGet("me")]
    [Authorize]
    public IActionResult Me()
    {
        // claim ใน JWT เก็บทุกค่าเป็นสตริง ถ้าคืน userId ตรง ๆ จะได้ "5" ไม่ใช่ 5
        // ซึ่งไม่ตรงกับ /login ที่คืนเป็นตัวเลข แล้วฝั่ง frontend จะเขียน
        //   request.userId === currentUser.userId
        // แล้วได้ 5 === "5" เป็น false โดยไม่มี error อะไรเตือนเลย
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        return Ok(new
        {
            userId,
            name = User.FindFirstValue(ClaimTypes.Name),
            email = User.FindFirstValue(ClaimTypes.Email),
            role = User.FindFirstValue(ClaimTypes.Role)
        });
    }
}
