using RoadReport.Api.Constants;
using RoadReport.Api.DTOs;
using RoadReport.Api.Models;
using RoadReport.Api.Repositories;

namespace RoadReport.Api.Services;

// Service = ที่วาง business logic (ตรวจไฟล์, อัปขึ้น storage, สั่งเขียน DB, เก็บกวาดเมื่อพัง)
public class RequestService : IRequestService
{
    private const int MaxImages = 5;
    private const long MaxImageBytes = 5 * 1024 * 1024;

    private readonly IRequestRepository _repo;
    private readonly IStorageService _storage;
    private readonly ILogger<RequestService> _logger;

    public RequestService(IRequestRepository requestRepo, IStorageService storageService, ILogger<RequestService> logger)
    {
        _repo = requestRepo;
        _storage = storageService;
        _logger = logger;
    }

    public async Task<CreateRequestResponse?> CreateAsync(int userId, CreateRequestParameter param, CancellationToken cancellationToken = default)
    {
        var images = param.Images ?? [];

        // ตรวจไฟล์ให้ครบทุกใบก่อน แล้วค่อยเริ่มอัป
        // ถ้าตรวจไปอัปไปแล้วใบที่ 4 ไม่ผ่าน จะต้องไปตามลบ 3 ใบแรกทิ้งโดยไม่จำเป็น
        var validated = ValidateImages(images);

        // ลำดับสำคัญ: อัปรูปก่อน แล้วค่อยเขียน DB
        // MinIO กับ SQL Server อยู่คนละระบบ ทำ transaction ร่วมกันไม่ได้ เลยต้องเลือกว่าจะพังแบบไหน
        //   เขียน DB ก่อน -> พัง = มีคำร้องไม่มีรูปโผล่ให้ผู้ใช้เห็น ข้อมูลผิด
        //   อัปรูปก่อน    -> พัง = มีไฟล์ขยะใน MinIO ที่ไม่มีใครเห็น ลบทิ้งได้
        var uploadedKeys = new List<string>();

        try
        {
            foreach (var (file, contentType) in validated)
            {
                uploadedKeys.Add(await _storage.UploadAsync(file, contentType, cancellationToken));
            }

            var model = await _repo.CreateAsync(userId, param, uploadedKeys);

            if (model is null)
            {
                throw new InvalidOperationException("ไม่สามารถบันทึกคำร้องได้");
            }

            return MapToResponse(model, uploadedKeys);
        }
        catch
        {
            // อัปไปแล้วแต่เขียน DB ไม่สำเร็จ -> ไฟล์พวกนี้ไม่มีแถวในฐานข้อมูลอ้างถึง เป็นขยะล้วน
            await CleanupAsync(uploadedKeys);
            throw;
        }
    }

    public async Task<RequestListResponse> ListAsync(int userId, string role, ListRequestParameter param)
    {
        // ยอดรวมมาทาง output param แยกจากแถว จึงถูกต้องเสมอแม้หน้าที่ขอจะไม่มีแถวเหลือ
        var (rows, totalCount) = await _repo.ListAsync(userId, role, param);

        return new RequestListResponse
        {
            Page = param.Page,
            PageSize = param.PageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)param.PageSize),
            Items = [.. rows.Select(MapToListItem)]
        };
    }

    // แอดมินตั้งระดับความสำคัญแล้วปล่อยงานเข้าคิวช่าง
    //
    // userId ที่ส่งเข้า SP คือ id ของแอดมิน ไม่ใช่ของช่าง
    // SP เอาไปเขียนเป็น changed_by ของแถวประวัติ ซึ่งมีผลกับการคำนวณ started_at
    public async Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> ApproveAsync(
        int requestId, int userId, string role, ApproveRequestParameter param)
    {
        var (code, message) = await _repo.ApproveAsync(requestId, userId, param.Priority, param.Comment);
        return await WithFreshDetailAsync(code, message, requestId, userId, role);
    }

    public async Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> AcceptAsync(int requestId, int userId, string role)
    {
        var (code, message) = await _repo.AcceptAsync(requestId, userId);
        return await WithFreshDetailAsync(code, message, requestId, userId, role);
    }

    public async Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> StartAsync(int requestId, int userId, string role, StartRequestParameter param)
    {
        var (code, message) = await _repo.StartAsync(requestId, userId, param.Comment);
        return await WithFreshDetailAsync(code, message, requestId, userId, role);
    }

    public async Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> CompleteAsync(
        int requestId, int userId, string role, CompleteRequestParameter param, CancellationToken cancellationToken = default)
    {
        var images = param.Images ?? [];

        // รูปหลังซ่อมบังคับอย่างน้อย 1 ใบ เป็นหลักฐานว่าซ่อมจริง
        // เช็คที่นี่ก่อนเพื่อให้ได้ข้อความที่ชัด แทนที่จะปล่อยไปให้ SP ปฏิเสธ
        if (images.Count == 0)
        {
            throw new InvalidOperationException("ต้องแนบรูปหลังซ่อมอย่างน้อย 1 รูป");
        }

        // ใช้ตัวตรวจไฟล์ชุดเดียวกับตอนสร้างคำร้อง (ตรวจ magic bytes ไม่เชื่อ ContentType)
        var validated = ValidateImages(images);

        var uploadedKeys = new List<string>();

        try
        {
            foreach (var (file, contentType) in validated)
            {
                uploadedKeys.Add(await _storage.UploadAsync(file, contentType, cancellationToken));
            }

            var (code, message) = await _repo.CompleteAsync(requestId, userId, param.Summary, uploadedKeys);

            // SP ปฏิเสธ = รูปที่อัปไปแล้วไม่มีแถวใน DB อ้างถึง เป็นขยะล้วน ต้องเก็บกวาด
            if (code != ActionResultCodes.Ok)
            {
                await CleanupAsync(uploadedKeys);
                return (code, message, null);
            }

            return (code, message, await GetByIdAsync(requestId, userId, role));
        }
        catch
        {
            await CleanupAsync(uploadedKeys);
            throw;
        }
    }

    // ทุก action ที่สำเร็จจะคืนสถานะล่าสุดของงานกลับไปด้วย
    // หน้าจอจะได้ไทม์ไลน์และสถานะใหม่ทันทีโดยไม่ต้องยิงซ้ำ และได้ใช้ GetByIdAsync เดิมซ้ำฟรี ๆ
    private async Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> WithFreshDetailAsync(
        string code, string? message, int requestId, int userId, string role)
    {
        if (code != ActionResultCodes.Ok)
        {
            return (code, message, null);
        }

        return (code, message, await GetByIdAsync(requestId, userId, role));
    }

    public async Task<RequestListResponse> ListQueueAsync(int userId, string role, QueueRequestParameter param)
    {
        var (rows, totalCount) = await _repo.ListQueueAsync(userId, role, param);

        return new RequestListResponse
        {
            Page = param.Page,
            PageSize = param.PageSize,
            TotalCount = totalCount,
            TotalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)param.PageSize),
            Items = [.. rows.Select(MapToListItem)]
        };
    }

    public async Task<RequestDetailResponse?> GetByIdAsync(int requestId, int userId, string role)
    {
        var (detail, images, history) = await _repo.GetByIdAsync(requestId, userId, role);

        // ไม่พบ กับ ไม่มีสิทธิ์ ถูกยุบเป็นเคสเดียวกันตั้งแต่ใน SP แล้ว
        // ถ้าแยกเป็น 404 กับ 403 คนยิงจะอ่านจากรหัสได้ว่า id ไหนมีอยู่จริงในระบบ
        if (detail is null)
        {
            return null;
        }

        return new RequestDetailResponse
        {
            Id = detail.Id,
            Code = detail.Code,
            UserId = detail.UserId,
            ReporterName = detail.ReporterName,
            ReporterPhone = detail.ReporterPhone,
            TechnicianId = detail.TechnicianId,
            TechnicianName = detail.TechnicianName,
            Title = detail.Title,
            Description = detail.Description,
            Latitude = detail.Latitude,
            Longitude = detail.Longitude,
            Status = detail.Status,
            DisplayStatus = detail.DisplayStatus,
            Priority = detail.Priority,

            CreatedAt = DateTime.SpecifyKind(detail.CreatedAt, DateTimeKind.Utc),
            CompletedAt = ToUtc(detail.CompletedAt),
            AcceptedAt = ToUtc(detail.AcceptedAt),
            ApprovedAt = ToUtc(detail.ApprovedAt),
            StartedAt = ToUtc(detail.StartedAt),

            Images = [.. images.Select(i => new RequestImageDetailResponse
            {
                ImageId = i.ImageId,
                ObjectKey = i.ObjectKey,
                ImageUrl = _storage.BuildPublicUrl(i.ObjectKey),
                Stage = i.Stage,
                UploadedAt = DateTime.SpecifyKind(i.UploadedAt, DateTimeKind.Utc)
            })],

            History = [.. history.Select(h => new StatusHistoryResponse
            {
                HistoryId = h.HistoryId,
                Status = h.Status,
                ChangedBy = h.ChangedBy,
                ChangedByName = h.ChangedByName,
                ChangedByRole = h.ChangedByRole,
                ChangedAt = DateTime.SpecifyKind(h.ChangedAt, DateTimeKind.Utc),
                Comment = h.Comment
            })]
        };
    }

    private RequestListItemResponse MapToListItem(RequestListModel row)
    {
        return new RequestListItemResponse
        {
            Id = row.Id,
            Code = row.Code,
            UserId = row.UserId,
            ReporterName = row.ReporterName,
            TechnicianId = row.TechnicianId,
            TechnicianName = row.TechnicianName,
            Title = row.Title,
            Description = row.Description,
            Latitude = row.Latitude,
            Longitude = row.Longitude,
            Status = row.Status,
            DisplayStatus = row.DisplayStatus,
            Priority = row.Priority,

            // DB เก็บเป็น UTC แต่ค่าที่อ่านกลับมามี Kind = Unspecified
            // ถ้าไม่ SpecifyKind JSON จะไม่มี Z ต่อท้าย แล้ว JavaScript จะตีความเป็นเวลาท้องถิ่น
            // ทำให้เวลาเพี้ยนไป 7 ชั่วโมง
            CreatedAt = DateTime.SpecifyKind(row.CreatedAt, DateTimeKind.Utc),
            CompletedAt = ToUtc(row.CompletedAt),
            AcceptedAt = ToUtc(row.AcceptedAt),
            ApprovedAt = ToUtc(row.ApprovedAt),
            StartedAt = ToUtc(row.StartedAt),

            ImageCount = row.ImageCount,

            // DB เก็บแค่ object key ส่วน URL เต็มประกอบตอนตอบกลับ
            // เพราะ host/port/bucket เปลี่ยนได้ แต่ key ไม่เปลี่ยน
            ThumbnailUrl = string.IsNullOrEmpty(row.ThumbnailObjectKey)
                ? null
                : _storage.BuildPublicUrl(row.ThumbnailObjectKey)
        };
    }

    private static DateTime? ToUtc(DateTime? value)
    {
        return value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : null;
    }

    private static List<(IFormFile File, string ContentType)> ValidateImages(List<IFormFile> images)
    {
        if (images.Count > MaxImages)
        {
            throw new InvalidOperationException($"แนบรูปได้สูงสุด {MaxImages} รูป");
        }

        var validated = new List<(IFormFile, string)>();

        for (var i = 0; i < images.Count; i++)
        {
            var file = images[i];
            var position = i + 1;

            if (file.Length == 0)
            {
                throw new InvalidOperationException($"ไฟล์รูปที่ {position} เป็นไฟล์ว่าง");
            }

            if (file.Length > MaxImageBytes)
            {
                throw new InvalidOperationException($"ไฟล์รูปที่ {position} มีขนาดเกิน {MaxImageBytes / 1024 / 1024} MB");
            }

            var contentType = DetectImageContentType(file);

            if (contentType is null)
            {
                throw new InvalidOperationException($"ไฟล์รูปที่ {position} ไม่ใช่รูปภาพที่รองรับ (รองรับเฉพาะ JPEG, PNG, WebP)");
            }

            validated.Add((file, contentType));
        }

        return validated;
    }

    // อ่าน "magic bytes" ของไฟล์แทนที่จะเชื่อ file.ContentType
    //
    // ทำไมต้องอ่านเอง:
    //   ContentType กับนามสกุลไฟล์มาจาก client ทั้งคู่ ปลอมได้ด้วยการ rename ไฟล์เฉย ๆ
    //   และ bucket เราเปิด public read ถ้าปล่อยให้อัปไฟล์อะไรก็ได้ที่ตั้งชื่อว่า .jpg
    //   คนร้ายอัป HTML หรือ SVG ที่ฝัง <script> ขึ้นไปแล้วหลอกให้คนเปิด
    //   จะกลายเป็น stored XSS ที่รันบน origin ของ MinIO
    //
    //   SVG เป็นไฟล์ข้อความ ไม่มี magic bytes ของรูป binary เลยตกด่านนี้ไปเองอัตโนมัติ
    private static string? DetectImageContentType(IFormFile file)
    {
        Span<byte> header = stackalloc byte[12];

        using var stream = file.OpenReadStream();
        var read = stream.Read(header);

        if (read < 12)
        {
            return null;
        }

        // JPEG: FF D8 FF
        if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
        {
            return "image/jpeg";
        }

        // PNG: 89 50 4E 47 0D 0A 1A 0A
        if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47
            && header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
        {
            return "image/png";
        }

        // WebP: "RIFF" ที่ byte 0-3 แล้ว "WEBP" ที่ byte 8-11 (byte 4-7 เป็นขนาดไฟล์)
        if (header[0] == (byte)'R' && header[1] == (byte)'I' && header[2] == (byte)'F' && header[3] == (byte)'F'
            && header[8] == (byte)'W' && header[9] == (byte)'E' && header[10] == (byte)'B' && header[11] == (byte)'P')
        {
            return "image/webp";
        }

        return null;
    }

    private async Task CleanupAsync(List<string> objectKeys)
    {
        foreach (var key in objectKeys)
        {
            try
            {
                await _storage.DeleteAsync(key);
            }
            catch (Exception ex)
            {
                // ห้าม throw ทับ error เดิมที่เป็นสาเหตุจริงของการเก็บกวาดรอบนี้
                // ลบไม่ได้ก็แค่มีไฟล์ค้าง ซึ่งไม่กระทบผู้ใช้
                _logger.LogWarning(ex, "ลบไฟล์ค้าง {ObjectKey} ใน MinIO ไม่สำเร็จ", key);
            }
        }
    }

    private CreateRequestResponse MapToResponse(RequestModel model, List<string> objectKeys)
    {
        return new CreateRequestResponse
        {
            Id = model.Id,
            UserId = model.UserId,
            TechnicianId = model.TechnicianId,
            Title = model.Title,
            Description = model.Description,
            Latitude = model.Latitude,
            Longitude = model.Longitude,
            Status = model.Status,
            Priority = model.Priority,

            // DB เก็บเป็น UTC แต่ค่าที่อ่านกลับมามี Kind = Unspecified
            // ถ้าไม่ SpecifyKind JSON จะออกมาเป็น "2026-11-11T08:24:28" ไม่มี Z
            // แล้ว JavaScript จะตีความเป็นเวลาท้องถิ่น ทำให้เวลาเพี้ยนไป 7 ชั่วโมง
            CreatedAt = DateTime.SpecifyKind(model.CreatedAt, DateTimeKind.Utc),
            CompletedAt = model.CompletedAt.HasValue
                ? DateTime.SpecifyKind(model.CompletedAt.Value, DateTimeKind.Utc)
                : null,

            Images = [.. objectKeys.Select(key => new RequestImageResponse
            {
                ObjectKey = key,
                ImageUrl = _storage.BuildPublicUrl(key),
                Stage = "before"
            })]
        };
    }
}
