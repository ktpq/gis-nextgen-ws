using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/request/{id}/approve
//
// ตั้งใจไม่มีฟิลด์ Status ให้ส่งมา
// การอนุมัติมีความหมายเดียวคือ Submitted -> InProgress เสมอ
// ถ้าเปิดให้ client ระบุสถานะปลายทางเอง แอดมินจะข้ามขั้นตอนไปปิดงานเองได้
public class ApproveRequestParameter
{
    [Required(ErrorMessage = "กรุณาเลือกระดับความสำคัญ")]
    [RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "ระดับความสำคัญไม่ถูกต้อง")]
    public string Priority { set; get; } = string.Empty;

    // ข้อความที่แอดมินบันทึกตอนตรวจสอบ ไม่บังคับ
    // ไม่ส่งมา SP จะประกอบข้อความมาตรฐานให้เอง
    [MaxLength(500, ErrorMessage = "ข้อความยาวได้ไม่เกิน 500 ตัวอักษร")]
    public string? Comment { set; get; }
}
