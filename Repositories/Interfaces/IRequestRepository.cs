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
}
