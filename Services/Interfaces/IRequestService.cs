using RoadReport.Api.DTOs;

namespace RoadReport.Api.Services;

public interface IRequestService
{
    // userId มาจาก JWT claim ที่ Controller อ่านมาให้ ไม่ได้มาจาก param
    Task<CreateRequestResponse?> CreateAsync(int userId, CreateRequestParameter param, CancellationToken cancellationToken = default);

    // role มาจาก JWT claim เช่นกัน เป็นตัวตัดสินว่าจะเห็นคำร้องของใครบ้าง
    Task<RequestListResponse> ListAsync(int userId, string role, ListRequestParameter param);

    // คืน null เมื่อไม่พบ หรือไม่มีสิทธิ์ดู — Controller แปลงเป็น 404 ทั้งสองกรณี
    Task<RequestDetailResponse?> GetByIdAsync(int requestId, int userId, string role);

    // คิวงานที่รอช่างรับ ใช้รูปแบบ response เดียวกับ ListAsync
    Task<RequestListResponse> ListQueueAsync(int userId, string role, QueueRequestParameter param);

    // action คืนรหัสผลพร้อมสถานะล่าสุดของงาน (Detail มีค่าเฉพาะตอนสำเร็จ)
    Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> ApproveAsync(int requestId, int userId, string role, ApproveRequestParameter param);

    Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> AcceptAsync(int requestId, int userId, string role);

    Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> StartAsync(int requestId, int userId, string role, StartRequestParameter param);

    Task<(string ResultCode, string? Message, RequestDetailResponse? Detail)> CompleteAsync(int requestId, int userId, string role, CompleteRequestParameter param, CancellationToken cancellationToken = default);
}
