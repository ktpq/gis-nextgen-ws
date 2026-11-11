using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

public interface IUserRepository
{
    // คืนเฉพาะบัญชีพนักงาน (Admin / Technician) ไม่เคยคืนประชาชน
    Task<List<UserListModel>> ListAsync(ListUserParameter param);

    // ใช้ SP USER_REGISTER_I ตัวเดียวกับ flow สมัครสมาชิก
    // ต่างกันแค่ผู้เรียกเป็นคนกำหนด role แทนที่จะ hard-code เป็น User
    Task<(string ResultCode, string? Message, CreatedUserModel? Created)> CreateAsync(CreateUserParameter param, string passwordHash);

    // actorId คือแอดมินที่กดมา (จาก JWT) ใช้กันไม่ให้ทำกับตัวเองในทางที่ย้อนกลับไม่ได้
    Task<(string ResultCode, string? Message)> UpdateAsync(int targetId, int actorId, UpdateUserParameter param);

    Task<(string ResultCode, string? Message)> SetActiveAsync(int targetId, int actorId, bool isActive);

    // ใช้ดึงแถวเดียวหลังแก้ไขสำเร็จ เพื่อคืนสถานะล่าสุดกลับไป
    Task<UserListModel?> GetByIdAsync(int userId);
}
