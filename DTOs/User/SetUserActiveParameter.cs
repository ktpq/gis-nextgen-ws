using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ PATCH /api/user/{id}/active
//
// ใช้ bool? + [Required] เพื่อให้ "ไม่ส่งค่ามา" ต่างจาก "ส่ง false มา"
// ถ้าเป็น bool ธรรมดา body ว่างจะกลายเป็น false เงียบ ๆ แล้วปิดบัญชีคนโดยไม่ได้ตั้งใจ
public class SetUserActiveParameter
{
    [Required(ErrorMessage = "กรุณาระบุสถานะการใช้งาน")]
    public bool? IsActive { set; get; }
}
