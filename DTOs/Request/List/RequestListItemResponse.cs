namespace RoadReport.Api.DTOs;

// คำร้องหนึ่งแถวใน list — ตั้งชื่อฟิลด์ให้ตรงกับ interface RepairRequest ที่ Angular มีอยู่แล้ว
public class RequestListItemResponse
{
    public int Id { set; get; }

    // รหัสที่ผู้ใช้เห็น เช่น RR-69-0001 ประกอบใน SP จาก created_at + id
    public string Code { set; get; } = string.Empty;

    public int UserId { set; get; }
    public string? ReporterName { set; get; }
    public int? TechnicianId { set; get; }
    public string? TechnicianName { set; get; }

    public string Title { set; get; } = string.Empty;
    public string? Description { set; get; }
    public decimal Latitude { set; get; }
    public decimal Longitude { set; get; }

    public string Status { set; get; } = string.Empty;
    public string DisplayStatus { set; get; } = string.Empty;
    public string? Priority { set; get; }

    public DateTime CreatedAt { set; get; }
    public DateTime? CompletedAt { set; get; }

    // เวลาที่ช่างกดรับงาน ใช้เติมเวลาให้ขั้น "ช่างรับงาน" บนไทม์ไลน์
    public DateTime? AcceptedAt { set; get; }
    public DateTime? ApprovedAt { set; get; }
    public DateTime? StartedAt { set; get; }

    public int ImageCount { set; get; }

    // URL เต็มของรูปใบแรก ประกอบจาก object_key ตอนตอบกลับ
    // null = คำร้องนี้ไม่มีรูป
    public string? ThumbnailUrl { set; get; }
}
