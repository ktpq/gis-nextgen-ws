using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoadReport.Api.DTOs;
using RoadReport.Api.Services;

namespace RoadReport.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class RequestController : ControllerBase
{
    private readonly IRequestService _requestService;

    public RequestController(IRequestService requestService)
    {
        _requestService = requestService;
    }

    // [Authorize] ที่ระดับ class รับประกันว่ามี token ที่ใช้ได้แล้ว
    // แต่ยังเช็คซ้ำเผื่อ claim หายหรือเสียรูป ซึ่งแปลว่า token นั้นใช้ไม่ได้จริง
    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }

    // GET api/request
    //
    // endpoint เดียวใช้ได้ทั้ง 3 role โดยตัดสินขอบเขตจาก role ใน token
    //   User       -> เห็นเฉพาะคำร้องที่ตัวเองแจ้ง
    //   Technician -> เห็นเฉพาะงานที่ตัวเองรับ
    //   Admin      -> เห็นทั้งหมด
    //
    // ไม่มีพารามิเตอร์ userId หรือ role ให้ client ส่งมาเลย ทั้งสองค่าอ่านจาก claim เท่านั้น
    [HttpGet]
    public async Task<ActionResult<RequestListResponse>> List([FromQuery] ListRequestParameter param)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            return Ok(await _requestService.ListAsync(userId, role, param));
        }
        catch (InvalidOperationException ex)
        {
            // รวมถึงกรณี role ไม่อยู่ใน 3 ค่าที่ SP รู้จัก ซึ่ง SP ปฏิเสธมาเป็น PO_STATUS = 0
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // GET api/request/{id}
    //
    // {id:int} เป็น route constraint ทำให้ /api/request/abc ตกไปตั้งแต่ชั้น routing
    // ไม่หลุดเข้ามาแล้วค่อย parse พังข้างใน
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RequestDetailResponse>> GetById(int id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        
        try
        {
            var result = await _requestService.GetByIdAsync(id, userId, role);

            // ตอบ 404 เหมือนกันทั้งกรณีไม่มีคำร้องใบนี้จริง และกรณีมีแต่ไม่ใช่ของคนที่ขอ
            // ถ้าแยกเป็น 403 กับ 404 คนยิงจะไล่ id ไปเรื่อย ๆ แล้วอ่านจากรหัสได้ว่า
            // ระบบมีคำร้องทั้งหมดกี่ใบและ id ไหนมีอยู่จริง
            if (result is null)
            {
                return NotFound(new { status = "Failed", message = "ไม่พบคำร้องที่ระบุ" });
            }

            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/request
    //
    // รับเป็น multipart/form-data เพราะมีไฟล์รูปแนบมาด้วย
    // ค่าขีดจำกัดขนาด: 5 รูป x 5 MB = 25 MB บวกส่วนหัวของ multipart
    // ค่า default ของ Kestrel คือ ~28.6 MB ซึ่งเฉียดเกินไป เลยระบุให้ชัดเป็น 32 MB
    [HttpPost]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(32 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 32 * 1024 * 1024)]
    public async Task<ActionResult<CreateRequestResponse>> Create(
        [FromForm] CreateRequestParameter param,
        CancellationToken cancellationToken)
    {
        // ไม่รับ user_id จาก body เด็ดขาด อ่านจาก claim ใน token เท่านั้น
        // ไม่งั้นใครก็แจ้งเรื่องในนามคนอื่นได้
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        try
        {
            var result = await _requestService.CreateAsync(userId, param, cancellationToken);

            if (result is null)
            {
                return BadRequest(new { status = "Failed", message = "ไม่สามารถบันทึกคำร้องได้" });
            }

            // ยังไม่ใส่ header Location เพราะยังไม่มี endpoint GET /api/request/{id}
            // ไว้เพิ่มตอนทำ REQUESTS_Q
            return StatusCode(StatusCodes.Status201Created, result);
        }
        catch (InvalidOperationException ex)
        {
            // ข้อความมาจาก 2 แหล่ง: validation ไฟล์ใน RequestService
            // และ PO_STATUS_MSG ของ SP ซึ่งเขียนมาให้ผู้ใช้อ่านได้อยู่แล้ว
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }
}
