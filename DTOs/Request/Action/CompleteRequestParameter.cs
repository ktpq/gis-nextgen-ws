using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/request/{id}/complete
// รับเป็น multipart/form-data เพราะมีไฟล์รูปหลังซ่อมแนบมาด้วย
public class CompleteRequestParameter
{
    // ข้อความสรุปการซ่อม ไม่บังคับ
    // ถ้าไม่ส่งมา SP จะใส่ข้อความอัตโนมัติว่าปิดงานพร้อมแนบรูปกี่รูป
    [MaxLength(500, ErrorMessage = "ข้อความสรุปยาวได้ไม่เกิน 500 ตัวอักษร")]
    public string? Summary { set; get; }

    // ต่างจากตอนสร้างคำร้องตรงที่รูปหลังซ่อม "บังคับ" อย่างน้อย 1 ใบ
    // เป็นหลักฐานว่าซ่อมจริง — ตรวจจำนวนใน RequestService เพราะ DataAnnotations
    // เช็คจำนวนสมาชิกของ List<IFormFile> ไม่ได้
    public List<IFormFile>? Images { set; get; }
}
