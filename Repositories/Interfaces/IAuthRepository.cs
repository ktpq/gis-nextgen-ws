using RoadReport.Api.DTOs;
using RoadReport.Api.Models;

namespace RoadReport.Api.Repositories;

public interface IAuthRepository
{
    // คืน UserModel (ไม่ใช่ Response DTO) เพราะ AuthService ต้องใช้ PasswordHash ไปเทียบรหัสผ่าน
    // null = ไม่พบอีเมลนี้ในระบบ (ไม่ใช่ error)
    Task<UserModel?> GetUserByEmailAsync(string email);

    // role แยกเป็นพารามิเตอร์ต่างหาก ไม่ได้อยู่ใน RegisterParameter
    // เพื่อให้คนเรียกเป็นผู้กำหนดว่าจะสร้าง user สิทธิ์อะไร ไม่ใช่ client
    Task<RegisterResponse?> RegisterAsync(RegisterParameter param, string passwordHash, string role);
}
