using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/auth/login
public class LoginParameter
{
    [Required(ErrorMessage = "กรุณาระบุอีเมล")]
    [EmailAddress(ErrorMessage = "รูปแบบอีเมลไม่ถูกต้อง")]
    public string Email { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณาระบุรหัสผ่าน")]
    public string Password { set; get; } = string.Empty;
}
