using System.ComponentModel.DataAnnotations;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาเข้าของ POST /api/request
// รับเป็น multipart/form-data เพราะมีไฟล์รูปแนบมาด้วย
//
// ตั้งใจไม่มีฟิลด์ UserId ที่นี่
// Controller อ่าน userId จาก JWT claim แทน ถ้าเปิดให้ client ส่งมาเอง
// ใครก็แจ้งเรื่องในนามคนอื่นได้ (ช่องโหว่แบบเดียวกับที่ปิดไปแล้วตอน register ไม่ให้ส่ง role)
public class CreateRequestParameter
{
    [Required(ErrorMessage = "กรุณาระบุหัวข้อ")]
    [MinLength(5, ErrorMessage = "หัวข้อต้องมีอย่างน้อย 5 ตัวอักษร")]
    [MaxLength(150, ErrorMessage = "หัวข้อยาวได้ไม่เกิน 150 ตัวอักษร")]
    public string Title { set; get; } = string.Empty;

    [MaxLength(500, ErrorMessage = "รายละเอียดยาวได้ไม่เกิน 500 ตัวอักษร")]
    public string? Description { set; get; }

    // ประกาศเป็น decimal? (nullable) ทั้งที่พิกัดเป็นค่าบังคับ
    // เพราะถ้าใช้ decimal ธรรมดาแล้ว client ไม่ส่งค่ามา model binding จะเติม 0 ให้เงียบ ๆ
    // [Required] จะไม่จับ แล้วเราจะได้พิกัด (0,0) ซึ่งอยู่กลางอ่าวกินีโดยไม่มีใครรู้
    // พอเป็น nullable ค่าที่หายไปจะกลายเป็น null แล้ว [Required] จับได้จริง
    [Required(ErrorMessage = "กรุณาระบุละติจูด")]
    [Range(-90, 90, ErrorMessage = "ละติจูดต้องอยู่ระหว่าง -90 ถึง 90")]
    public decimal? Latitude { set; get; }

    [Required(ErrorMessage = "กรุณาระบุลองจิจูด")]
    [Range(-180, 180, ErrorMessage = "ลองจิจูดต้องอยู่ระหว่าง -180 ถึง 180")]
    public decimal? Longitude { set; get; }

    // ไม่บังคับแนบรูป ข้อจำกัดจำนวน/ขนาด/ชนิดไฟล์ตรวจใน RequestService
    // (DataAnnotations ตรวจเรื่องพวกนี้ไม่ได้ และต้องอ่าน magic bytes ของไฟล์ด้วย)
    public List<IFormFile>? Images { set; get; }
}
