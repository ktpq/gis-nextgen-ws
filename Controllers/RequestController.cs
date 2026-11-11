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
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(rawUserId, out var userId))
        {
            // [Authorize] ผ่านมาแล้วแต่ claim หายหรือเสียรูป แปลว่า token ใช้ไม่ได้จริง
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
