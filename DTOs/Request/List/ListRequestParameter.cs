using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ GET /api/request (อ่านจาก query string)
//
// ตั้งใจไม่มีฟิลด์ UserId และ Role ที่นี่
// Controller อ่านสองค่านั้นจาก JWT claim แทน ถ้าเปิดให้ client ส่ง role มาเอง
// ประชาชนก็ส่ง ?role=Admin มาดูคำร้องของคนทั้งเมืองได้
public class ListRequestParameter
{
    // CSV ของ display status เช่น "accepted,inProgress"
    // รับหลายค่าเพราะแท็บ "กำลังดำเนินการ" ของหน้าช่าง = accepted หรือ inProgress
    // ไม่ส่ง = เอาทุกสถานะ
    [RegularExpression(@"^[A-Za-z]+(,[A-Za-z]+)*$", ErrorMessage = "รูปแบบสถานะไม่ถูกต้อง")]
    public string? Status { set; get; }

    [RegularExpression("^(Low|Medium|High|Critical)$", ErrorMessage = "ระดับความสำคัญไม่ถูกต้อง")]
    public string? Priority { set; get; }

    // DateOnly ทำให้ binding รับได้เฉพาะรูปแบบ yyyy-MM-dd ตรงกับ <input type="date"> ที่หน้า admin ใช้
    public DateOnly? From { set; get; }
    public DateOnly? To { set; get; }

    [Range(1, int.MaxValue, ErrorMessage = "หน้าต้องเริ่มที่ 1")]
    public int Page { set; get; } = 1;

    [Range(1, 100, ErrorMessage = "จำนวนต่อหน้าต้องอยู่ระหว่าง 1 ถึง 100")]
    public int PageSize { set; get; } = 10;
}
