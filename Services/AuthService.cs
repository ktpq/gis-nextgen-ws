using RoadReport.Api.DTOs;
using RoadReport.Api.Repositories;

namespace RoadReport.Api.Services;

// Service = ที่วาง business logic (hash รหัสผ่าน, ตรวจรหัส, ตัดสินใจว่าจะออก token ให้ไหม)
public class AuthService : IAuthService
{
    // สมัครเองได้แค่สิทธิ์ User เท่านั้น
    // Technician/Admin ต้องให้ Admin เป็นคนสร้างผ่าน endpoint แยกในเฟสถัดไป
    private const string DefaultRole = "User";

    private readonly IAuthRepository _repo;
    private readonly IJwtTokenService _jwt;

    // รับ interface ผ่าน constructor (Dependency Injection) ตัวจริงถูกลงทะเบียนไว้ใน Program.cs
    public AuthService(IAuthRepository authRepo, IJwtTokenService jwtTokenService)
    {
        _repo = authRepo;
        _jwt = jwtTokenService;
    }

    public async Task<RegisterResponse?> RegisterAsync(RegisterParameter param)
    {
        
        var passwordHash = BCrypt.Net.BCrypt.HashPassword(param.Password);

        return await _repo.RegisterAsync(param, passwordHash, DefaultRole);
    }

    public async Task<LoginResponse?> LoginAsync(LoginParameter param)
    {
        var user = await _repo.GetUserByEmailAsync(param.Email);

        // ทั้ง 3 เคสข้างล่างคืน null เหมือนกันโดยตั้งใจ เพื่อให้ Controller ตอบข้อความกลาง ๆ
        // ถ้าแยกข้อความว่า "ไม่พบอีเมลนี้" กับ "รหัสผ่านผิด" เท่ากับบอกคนที่กำลังไล่เดา
        // ว่าอีเมลไหนมีอยู่จริงในระบบ (user enumeration)
        if (user is null)
        {
            return null;
        }

        
        bool passwordMatched;
        try
        {
            passwordMatched = BCrypt.Net.BCrypt.Verify(param.Password, user.PasswordHash);
        }
        catch (BCrypt.Net.SaltParseException)
        {
            // hash ในฐานข้อมูลเสียรูป (เช่นมีแถวเก่าที่เก็บรหัสผ่านดิบไว้) ถือว่า login ไม่ผ่าน
            return null;
        }

        if (!passwordMatched)
        {
            return null;
        }

        if (!user.IsActive)
        {
            return null;
        }

        var (token, expiresAt) = _jwt.GenerateToken(user);

        return new LoginResponse
        {
            AccessToken = token,
            ExpiresAt = expiresAt,
            UserId = user.Id,
            Name = user.Name,
            Email = user.Email,
            Role = user.Role
        };
    }
}
