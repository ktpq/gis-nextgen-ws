using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/user
// เงื่อนไขตรงกับฟอร์มในหน้าจอ เพื่อให้ error ที่ขึ้นสองฝั่งพูดเรื่องเดียวกัน
public class CreateUserParameter
{
    // สร้างได้เฉพาะบัญชีพนักงาน ประชาชนสมัครเองจากหน้าสมัครสมาชิก
    [Required(ErrorMessage = "กรุณาเลือกบทบาท")]
    [RegularExpression("^(Admin|Technician)$", ErrorMessage = "สร้างได้เฉพาะบัญชีแอดมินและช่าง")]
    public string Role { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณากรอกชื่อ-สกุล")]
    [MinLength(5, ErrorMessage = "ชื่อ-สกุลต้องยาวอย่างน้อย 5 ตัวอักษร")]
    [MaxLength(100, ErrorMessage = "ชื่อ-สกุลยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Name { set; get; } = string.Empty;

    // รูปแบบมีขีดตามที่ฟอร์มบังคับ เช่น 081-234-5678
    [Required(ErrorMessage = "กรุณากรอกเบอร์โทร")]
    [RegularExpression(@"^\d{3}-\d{3}-\d{4}$", ErrorMessage = "เบอร์โทรต้องอยู่ในรูปแบบ 0XX-XXX-XXXX")]
    public string Phone { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณากรอกอีเมล")]
    [EmailAddress(ErrorMessage = "รูปแบบอีเมลไม่ถูกต้อง")]
    [MaxLength(100, ErrorMessage = "อีเมลยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Email { set; get; } = string.Empty;

    // รหัสผ่านเริ่มต้นที่แอดมินตั้งให้ แล้วไปบอกเจ้าตัวเอง
    [Required(ErrorMessage = "กรุณากรอกรหัสผ่านเริ่มต้น")]
    [MinLength(8, ErrorMessage = "รหัสผ่านต้องมีอย่างน้อย 8 ตัวอักษร")]
    public string Password { set; get; } = string.Empty;
}
