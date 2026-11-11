using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

public interface IRequestRepository
{
    // userId มาจาก JWT claim ไม่ได้มาจาก param
    // objectKeys คือ key ของรูปที่อัปขึ้น MinIO สำเร็จแล้ว (ลิสต์ว่างได้ ถ้าไม่แนบรูป)
    Task<RequestModel?> CreateAsync(int userId, CreateRequestParameter param, IReadOnlyList<string> objectKeys);

    // role ตัดสินว่าจะเห็นคำร้องของใครบ้าง และต้องมาจาก JWT เท่านั้น ห้ามรับจาก query string
    // SP จะปฏิเสธ role ที่ไม่รู้จัก (fail closed) ไม่ใช่ปล่อยให้เห็นทั้งหมด
    // คืนยอดรวมแยกจากแถว เพราะถ้าหน้าที่ขอเลยท้ายไปแล้วจะไม่มีแถวให้แนบยอดรวมมาด้วย
    Task<(List<RequestListModel> Rows, int TotalCount)> ListAsync(int userId, string role, ListRequestParameter param);

    // Detail เป็น null = ไม่พบ หรือไม่มีสิทธิ์ดู (SP ไม่แยกสองกรณีนี้โดยตั้งใจ)
    // Images/History จะว่างด้วยเสมอเมื่อ Detail เป็น null
    Task<(RequestDetailModel? Detail, List<RequestImageModel> Images, List<StatusHistoryModel> History)>
        GetByIdAsync(int requestId, int userId, string role);

    // คิวงานที่รอช่างรับ — SP ปฏิเสธ role ที่ไม่ใช่ Technician เอง
    Task<(List<RequestListModel> Rows, int TotalCount)> ListQueueAsync(int userId, string role, QueueRequestParameter param);

    // action ทั้งสามคืน (รหัสผล, ข้อความสำหรับผู้ใช้) ให้ชั้นบนแปลงเป็น HTTP status
    Task<(string ResultCode, string? Message)> ApproveAsync(int requestId, int userId, string priority, string? comment);

    Task<(string ResultCode, string? Message)> AcceptAsync(int requestId, int userId);

    Task<(string ResultCode, string? Message)> StartAsync(int requestId, int userId, string? comment);

    // objectKeys คือ key ของรูปหลังซ่อมที่อัปขึ้น MinIO สำเร็จแล้ว (ต้องมีอย่างน้อย 1 ใบ)
    Task<(string ResultCode, string? Message)> CompleteAsync(int requestId, int userId, string? summary, IReadOnlyList<string> objectKeys);
}
