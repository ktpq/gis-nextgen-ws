using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/request/{id}/start
public class StartRequestParameter
{
    // ข้อความที่ช่างบันทึกตอนเริ่มงาน ไม่บังคับ
    // ถูกเก็บลง status_history.comment แล้วโชว์บนไทม์ไลน์
    [MaxLength(500, ErrorMessage = "ข้อความยาวได้ไม่เกิน 500 ตัวอักษร")]
    public string? Comment { set; get; }
}
