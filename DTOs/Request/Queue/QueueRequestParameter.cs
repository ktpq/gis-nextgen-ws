using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ GET /api/request/queue
//
// ไม่ได้ใช้ ListRequestParameter ร่วมกันเพราะคิวไม่มี filter สถานะ/ความสำคัญ/ช่วงวันที่
// "คิว" ถูกนิยามด้วยสถานะอยู่แล้ว (อนุมัติแล้วแต่ยังไม่มีช่างรับ) จึงเหลือแค่การแบ่งหน้า
public class QueueRequestParameter
{
    [Range(1, int.MaxValue, ErrorMessage = "หน้าต้องเริ่มที่ 1")]
    public int Page { set; get; } = 1;

    [Range(1, 100, ErrorMessage = "จำนวนต่อหน้าต้องอยู่ระหว่าง 1 ถึง 100")]
    public int PageSize { set; get; } = 20;
}
