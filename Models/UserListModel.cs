namespace RoadReport.Api.Models;

// Model = หน้าตาแถวที่ได้จาก SP USERS_Q
//
// จงใจ "ไม่มี" PasswordHash เลย ไม่ใช่แค่ไม่ map แต่ SP ก็ไม่ได้ดึงออกมาตั้งแต่แรก
// (ต่างจาก UserModel ที่ใช้ตอน login ซึ่งต้องมี hash ไว้เทียบรหัสผ่าน)
public class UserListModel
{
    public int Id { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;
    public string? Phone { set; get; }
    public string Role { set; get; } = string.Empty;
    public bool IsActive { set; get; }
    public DateTime CreatedAt { set; get; }

    // จำนวนงานที่ช่างคนนี้ถืออยู่ (status = InProgress)
    // เป็น 0 เสมอสำหรับแอดมิน
    public int ActiveJobs { set; get; }
}
