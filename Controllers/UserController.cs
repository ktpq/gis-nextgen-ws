using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoadReport.Api.Constants;
using RoadReport.Api.DTOs;
using RoadReport.Api.Services;

namespace RoadReport.Api.Controllers;

// หน้าจัดการบัญชีพนักงาน — แอดมินเท่านั้น
// ล็อกที่ระดับ class ทุก endpoint ข้างในจึงได้สิทธิ์เดียวกันหมด ไม่ต้องไล่ติดทีละอัน
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = UserRoles.Admin)]
public class UserController : ControllerBase
{
    private readonly IUserService _userService;

    public UserController(IUserService userService)
    {
        _userService = userService;
    }

    // GET api/user?role=Technician&includeInactive=false
    //
    // คืนเฉพาะบัญชี Admin กับ Technician ไม่เคยคืนประชาชน
    // ไม่มีการแบ่งหน้า เพราะหน้าจอไม่มี และจำนวนพนักงานอยู่ในหลักสิบ
    [HttpGet]
    public async Task<ActionResult<UserListResponse>> List([FromQuery] ListUserParameter param)
    {
        try
        {
            return Ok(await _userService.ListAsync(param));
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/user
    //
    // สร้างบัญชีพนักงานพร้อมรหัสผ่านเริ่มต้นที่แอดมินตั้งให้
    // ใช้ SP ตัวเดียวกับตอนประชาชนสมัครเอง ต่างกันแค่ role ไม่ได้ถูก hard-code
    [HttpPost]
    public async Task<ActionResult<UserListItemResponse>> Create([FromBody] CreateUserParameter param)
    {
        var (code, message, user) = await _userService.CreateAsync(param);

        if (code == ActionResultCodes.Ok && user is not null)
        {
            return StatusCode(StatusCodes.Status201Created, user);
        }

        return MapFailure(code, message);
    }

    // PUT api/user/{id}
    //
    // แก้ชื่อ / เบอร์ / อีเมล / บทบาท — การเปลี่ยนบทบาทเกิดผ่าน endpoint นี้ ไม่ได้แยกเส้น
    // ไม่มีรหัสผ่าน เพราะหน้าจอซ่อนช่องนั้นตอนแก้ไข
    [HttpPut("{id:int}")]
    public async Task<ActionResult<UserListItemResponse>> Update(int id, [FromBody] UpdateUserParameter param)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var (code, message, user) = await _userService.UpdateAsync(id, actorId, param);

        return code == ActionResultCodes.Ok && user is not null
            ? Ok(user)
            : MapFailure(code, message);
    }

    // PATCH api/user/{id}/active
    //
    // ปุ่ม "ลบ" ในหน้าจอเรียกเส้นนี้ด้วย isActive = false
    // ไม่ลบแถวจริงเพราะติด FK และข้อความยืนยันในหน้าจอก็สื่อความหมายนี้อยู่แล้ว
    [HttpPatch("{id:int}/active")]
    public async Task<ActionResult<UserListItemResponse>> SetActive(int id, [FromBody] SetUserActiveParameter param)
    {
        if (!TryGetActorId(out var actorId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var (code, message, user) = await _userService.SetActiveAsync(id, actorId, param.IsActive!.Value);

        return code == ActionResultCodes.Ok && user is not null
            ? Ok(user)
            : MapFailure(code, message);
    }

    // แอดมินที่กดมา ใช้กันไม่ให้ทำกับตัวเองในทางที่ย้อนกลับไม่ได้
    private bool TryGetActorId(out int actorId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out actorId);
    }

    // แปลงรหัสผลจาก SP เป็น HTTP status
    //
    // แยก 409 ออกจาก 400 เพราะ "อีเมลนี้มีคนใช้แล้ว" ไม่ใช่ข้อมูลที่กรอกผิดรูปแบบ
    // แต่เป็นการชนกับสถานะปัจจุบันของระบบ ซึ่งฝั่งหน้าจอควรชี้ error ไปที่ช่องอีเมล
    private ActionResult MapFailure(string code, string? message)
    {
        var body = new { status = "Failed", message = message ?? "ไม่สามารถดำเนินการได้" };

        return code switch
        {
            ActionResultCodes.NotFound => NotFound(body),
            ActionResultCodes.Conflict => Conflict(body),
            _ => BadRequest(body)
        };
    }
}
