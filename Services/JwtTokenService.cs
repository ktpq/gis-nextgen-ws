using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.Tokens;
using RoadReport.Api.Models;

namespace RoadReport.Api.Services;

// หน้าที่เดียว: ปั๊ม JWT จากข้อมูล user
// ไม่ยุ่งกับ DB เลย เลยไม่ต้องมี repository
public class JwtTokenService : IJwtTokenService
{
    private readonly IConfiguration _config;

    public JwtTokenService(IConfiguration config)
    {
        _config = config;
    }

    public (string Token, DateTime ExpiresAt) GenerateToken(UserModel user)
    {
        var key = _config["Jwt:Key"] ?? string.Empty;

        // HMAC-SHA256 ต้องใช้ key อย่างน้อย 256 bit = 32 bytes ถ้าสั้นกว่านี้ library จะ throw
        // ดักไว้ตรงนี้เพื่อให้ error บอกสาเหตุตรง ๆ แทนข้อความงง ๆ จากข้างใน
        if (Encoding.UTF8.GetByteCount(key) < 32)
        {
            throw new InvalidOperationException("Jwt:Key ใน appsettings.json ต้องยาวอย่างน้อย 32 ตัวอักษร");
        }

        var minutes = int.TryParse(_config["Jwt:ExpiresMinutes"], out var parsed) ? parsed : 480;
        var expiresAt = DateTime.UtcNow.AddMinutes(minutes);

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Role, user.Role),
            new(ClaimTypes.Email, user.Email),
            new(ClaimTypes.Name, user.Name),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: _config["Jwt:Issuer"],
            audience: _config["Jwt:Audience"],
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt,
            signingCredentials: credentials);

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAt);
    }
}
