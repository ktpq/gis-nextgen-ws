using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ PUT /api/user/{id}
// ไม่มีรหัสผ่าน เพราะหน้าจอซ่อนช่องนั้นตอนแก้ไข และยังไม่มี flow รีเซ็ตรหัสผ่าน
public class UpdateUserParameter
{
    [Required(ErrorMessage = "กรุณาเลือกบทบาท")]
    [RegularExpression("^(Admin|Technician)$", ErrorMessage = "เปลี่ยนเป็นบทบาทนี้ไม่ได้")]
    public string Role { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณากรอกชื่อ-สกุล")]
    [MinLength(5, ErrorMessage = "ชื่อ-สกุลต้องยาวอย่างน้อย 5 ตัวอักษร")]
    [MaxLength(100, ErrorMessage = "ชื่อ-สกุลยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Name { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณากรอกเบอร์โทร")]
    [RegularExpression(@"^\d{3}-\d{3}-\d{4}$", ErrorMessage = "เบอร์โทรต้องอยู่ในรูปแบบ 0XX-XXX-XXXX")]
    public string Phone { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณากรอกอีเมล")]
    [EmailAddress(ErrorMessage = "รูปแบบอีเมลไม่ถูกต้อง")]
    [MaxLength(100, ErrorMessage = "อีเมลยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Email { set; get; } = string.Empty;
}
