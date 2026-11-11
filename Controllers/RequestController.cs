using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RoadReport.Api.Constants;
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

    // GET api/request/queue
    //
    // คิวงานที่แอดมินอนุมัติแล้วแต่ยังไม่มีช่างคนไหนกดรับ
    // ล็อกเป็นช่างเท่านั้นสองชั้น: ที่นี่ และใน SP อีกรอบ
    //
    // route "queue" ไม่ชนกับ {id:int} เพราะ constraint :int ไม่ match คำที่ไม่ใช่ตัวเลข
    [HttpGet("queue")]
    [Authorize(Roles = UserRoles.Technician)]
    public async Task<ActionResult<RequestListResponse>> Queue([FromQuery] QueueRequestParameter param)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            return Ok(await _requestService.ListQueueAsync(userId, role, param));
        }
        catch (InvalidOperationException ex)
        {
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

    // POST api/request/{id}/approve
    //
    // แอดมินตรวจสอบคำร้อง ตั้งระดับความสำคัญ แล้วปล่อยเข้าคิวให้ช่างกดรับเอง
    // ไม่มีการมอบหมายช่างตรงนี้ — งานเข้าคิวกลาง ช่างคนไหนก็รับได้ (REQUESTS_ACCEPT_U กันการแย่งกันไว้แล้ว)
    [HttpPost("{id:int}/approve")]
    [Authorize(Roles = UserRoles.Admin)]
    public async Task<ActionResult<RequestDetailResponse>> Approve(int id, [FromBody] ApproveRequestParameter param)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
        var (code, message, detail) = await _requestService.ApproveAsync(id, userId, role, param);

        return MapActionResult(code, message, detail);
    }

    // POST api/request/{id}/accept
    //
    // ช่างกดรับงานจากคิว ไม่มี body
    // การกันสองคนแย่งงานใบเดียวกันอยู่ใน SP (UPDATE ... WHERE technician_id IS NULL)
    [HttpPost("{id:int}/accept")]
    [Authorize(Roles = UserRoles.Technician)]
    public async Task<ActionResult<RequestDetailResponse>> Accept(int id)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            var (code, message, detail) = await _requestService.AcceptAsync(id, userId, role);
            return MapActionResult(code, message, detail);
        }
        catch (InvalidOperationException ex)
        {
            // ถ้า SP ที่ดึงงานกลับมาปฏิเสธ จะได้ 400 พร้อมข้อความไทยที่หน้าจอแสดงได้
            // ไม่ใช่ 500 ที่ตอบมาเป็น HTML แล้วฝั่งหน้าจออ่านสาเหตุไม่ออก
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/request/{id}/start
    //
    // ช่างกดเริ่มงาน — สถานะใน requests ไม่เปลี่ยน (เป็น InProgress อยู่แล้ว)
    // แต่จะมีแถวใหม่ใน status_history ซึ่งทำให้ displayStatus ขยับจาก accepted เป็น inProgress
    [HttpPost("{id:int}/start")]
    [Authorize(Roles = UserRoles.Technician)]
    public async Task<ActionResult<RequestDetailResponse>> Start(int id, [FromBody] StartRequestParameter? param)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            var (code, message, detail) = await _requestService.StartAsync(id, userId, role, param ?? new StartRequestParameter());
            return MapActionResult(code, message, detail);
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // POST api/request/{id}/complete
    //
    // ช่างปิดงาน ต้องแนบรูปหลังซ่อมอย่างน้อย 1 ใบ
    // ลำดับเหมือนตอนสร้างคำร้อง: ตรวจไฟล์ -> อัปขึ้น MinIO -> เขียน DB -> ถ้าพังให้ลบไฟล์ทิ้ง
    [HttpPost("{id:int}/complete")]
    [Authorize(Roles = UserRoles.Technician)]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(32 * 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = 32 * 1024 * 1024)]
    public async Task<ActionResult<RequestDetailResponse>> Complete(
        int id,
        [FromForm] CompleteRequestParameter param,
        CancellationToken cancellationToken)
    {
        if (!TryGetUserId(out var userId))
        {
            return Unauthorized(new { status = "Failed", message = "ไม่สามารถระบุตัวตนผู้ใช้ได้" });
        }

        var role = User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;

        try
        {
            var (code, message, detail) = await _requestService.CompleteAsync(id, userId, role, param, cancellationToken);
            return MapActionResult(code, message, detail);
        }
        catch (InvalidOperationException ex)
        {
            // ข้อความจากการตรวจไฟล์ เช่น ไม่ได้แนบรูป หรือไฟล์ไม่ใช่รูปภาพ
            return BadRequest(new { status = "Failed", message = ex.Message });
        }
    }

    // แปลงรหัสผลจาก SP เป็น HTTP status
    //
    // แยก 404 กับ 409 ออกจากกันเพราะความหมายต่างกันชัดเจน:
    //   404 = ไม่มีงานใบนี้ หรือมีแต่ไม่ใช่ของคุณ
    //   409 = เป็นงานของคุณจริง แต่สถานะตอนนี้ยังทำแบบนั้นไม่ได้
    // ฝั่งหน้าจอจะได้เลือกได้ว่าจะพากลับหน้ารายการ หรือแค่รีเฟรชแล้วบอกว่าสถานะเปลี่ยนไปแล้ว
    private ActionResult<RequestDetailResponse> MapActionResult(string code, string? message, RequestDetailResponse? detail)
    {
        if (code == ActionResultCodes.Ok && detail is not null)
        {
            return Ok(detail);
        }

        var body = new { status = "Failed", message = message ?? "ไม่สามารถดำเนินการได้" };

        return code switch
        {
            ActionResultCodes.NotFound => NotFound(body),
            ActionResultCodes.Conflict => Conflict(body),
            _ => BadRequest(body)
        };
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
