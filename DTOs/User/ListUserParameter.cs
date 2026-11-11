using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ GET /api/user
public class ListUserParameter
{
    // หน้าจอมี 2 แท็บ Admin กับ Technician · ไม่ส่ง = เอาทั้งสอง
    // ส่ง User มาจะถูกปฏิเสธ เพราะหน้านี้ไม่ได้ดูแลบัญชีประชาชน
    [RegularExpression("^(Admin|Technician)$", ErrorMessage = "บทบาทที่เลือกไม่ถูกต้อง")]
    public string? Role { set; get; }

    // true = เห็นบัญชีที่ถูกปิดการใช้งานด้วย ใช้ตอนอยากเปิดกลับ
    public bool IncludeInactive { set; get; }
}
