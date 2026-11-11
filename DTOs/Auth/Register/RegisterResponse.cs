namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาออกของ POST /api/auth/register
// ไม่มี PasswordHash และไม่มี token เพราะสมัครเสร็จแล้วต้องไป login เอง
public class RegisterResponse
{
    public int UserId { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;
    public string Role { set; get; } = string.Empty;
}
