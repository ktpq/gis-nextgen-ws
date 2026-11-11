namespace RoadReport.Api.DTOs;

// ผู้ใช้หนึ่งแถวในหน้าจัดการผู้ใช้ของแอดมิน
public class UserListItemResponse
{
    public int Id { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;

    // เก็บและคืนในรูปแบบที่มีขีด เช่น 081-234-5678 ตรงกับที่ฟอร์มฝั่งหน้าจอบังคับไว้
    // ถ้าตัดขีดออก พอโหลดกลับมาแก้ไข ฟอร์มจะไม่ผ่าน validator ของตัวเอง
    public string? Phone { set; get; }

    public string Role { set; get; } = string.Empty;
    public bool IsActive { set; get; }
    public DateTime CreatedAt { set; get; }

    // จำนวนงานที่ช่างถืออยู่ ใช้คุมว่าปิดบัญชีได้หรือยัง
    public int ActiveJobs { set; get; }
}
