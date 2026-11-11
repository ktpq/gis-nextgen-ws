namespace RoadReport.Api.Models;

// Model = หน้าตาข้อมูลที่ได้จาก SP USER_LOGIN_Q (ชื่อ property ต้องตรงกับ alias ที่ SP SELECT ออกมา)
// ใช้ภายในเท่านั้น ห้ามส่งออก API เด็ดขาดเพราะมี PasswordHash ติดมาด้วย
// ถ้าจะส่งข้อมูล user ออกไปให้ client ใช้ LoginResponse / RegisterResponse แทน
public class UserModel
{
    public int Id { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;
    public string PasswordHash { set; get; } = string.Empty;
    public string? Phone { set; get; }
    public string Role { set; get; } = string.Empty;
    public bool IsActive { set; get; }
}
