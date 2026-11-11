using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;


public class RegisterParameter
{
    [Required(ErrorMessage = "กรุณาระบุชื่อ")]
    [MaxLength(100, ErrorMessage = "ชื่อยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Name { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณาระบุอีเมล")]
    [EmailAddress(ErrorMessage = "รูปแบบอีเมลไม่ถูกต้อง")]
    [MaxLength(100, ErrorMessage = "อีเมลยาวได้ไม่เกิน 100 ตัวอักษร")]
    public string Email { set; get; } = string.Empty;

    [Required(ErrorMessage = "กรุณาระบุรหัสผ่าน")]
    [MinLength(8, ErrorMessage = "รหัสผ่านต้องมีอย่างน้อย 8 ตัวอักษร")]
    public string Password { set; get; } = string.Empty;

    [Phone(ErrorMessage = "รูปแบบเบอร์โทรไม่ถูกต้อง")]
    [MaxLength(20, ErrorMessage = "เบอร์โทรยาวได้ไม่เกิน 20 ตัวอักษร")]
    public string? Phone { set; get; }


}
