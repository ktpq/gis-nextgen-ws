using RoadReport.Api.DTOs;

namespace RoadReport.Api.Services;

public interface IAuthService
{
    Task<RegisterResponse?> RegisterAsync(RegisterParameter param);

    // null = login ไม่ผ่าน (ไม่พบอีเมล / รหัสผิด / บัญชีถูกระงับ)
    // จงใจไม่แยกสาเหตุออกมา ดูคำอธิบายใน AuthService.LoginAsync
    Task<LoginResponse?> LoginAsync(LoginParameter param);
}
