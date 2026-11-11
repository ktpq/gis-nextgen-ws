namespace RoadReport.Api.Models;

// Model = หน้าตาข้อมูลที่ได้จาก SP REQUESTS_I (ชื่อ property ต้องตรงกับ alias ที่ SP SELECT ออกมา)
// ใช้ภายในเท่านั้น ส่งออก API ให้ใช้ CreateRequestResponse แทน
public class RequestModel
{
    public int Id { set; get; }
    public int UserId { set; get; }
    public int? TechnicianId { set; get; }
    public string Title { set; get; } = string.Empty;
    public string? Description { set; get; }
    public decimal Latitude { set; get; }
    public decimal Longitude { set; get; }
    public string Status { set; get; } = string.Empty;
    public string? Priority { set; get; }

    // DB เก็บด้วย sysutcdatetime() เป็นเวลา UTC
    // แต่ค่าที่ Dapper อ่านกลับมาจะมี Kind = Unspecified
    // ตอนแปลงเป็น response ต้อง SpecifyKind เป็น Utc ก่อน ไม่งั้น JSON จะไม่มี Z ต่อท้าย
    // แล้วฝั่ง JavaScript จะตีความเป็นเวลาท้องถิ่นทำให้เพี้ยนไป 7 ชั่วโมง
    public DateTime CreatedAt { set; get; }
    public DateTime? CompletedAt { set; get; }
}
