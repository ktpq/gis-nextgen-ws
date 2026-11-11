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
}
