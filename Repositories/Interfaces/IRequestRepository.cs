using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

public interface IRequestRepository
{
    // userId มาจาก JWT claim ไม่ได้มาจาก param
    // objectKeys คือ key ของรูปที่อัปขึ้น MinIO สำเร็จแล้ว (ลิสต์ว่างได้ ถ้าไม่แนบรูป)
    Task<RequestModel?> CreateAsync(int userId, CreateRequestParameter param, IReadOnlyList<string> objectKeys);
}
