namespace RoadReport.Api.Models;

// Model = หน้าตาแถวที่ได้จาก SP REQUESTS_Q (ชื่อ property ต้องตรงกับ alias ที่ SP SELECT ออกมา)
// ใช้ภายในเท่านั้น ส่งออก API ให้ใช้ RequestListItemResponse แทน
public class RequestListModel
{
    public int Id { set; get; }
    public string Code { set; get; } = string.Empty;

    public int UserId { set; get; }
    public string? ReporterName { set; get; }
    public int? TechnicianId { set; get; }
    public string? TechnicianName { set; get; }

    public string Title { set; get; } = string.Empty;
    public string? Description { set; get; }
    public decimal Latitude { set; get; }
    public decimal Longitude { set; get; }

    // Status = ค่าดิบ 4 แบบที่เก็บใน DB
    // DisplayStatus = ค่า 6 แบบที่ UI ใช้ คำนวณใน SP จาก status + technician_id + status_history
    public string Status { set; get; } = string.Empty;
    public string DisplayStatus { set; get; } = string.Empty;
    public string? Priority { set; get; }

    public DateTime CreatedAt { set; get; }
    public DateTime? CompletedAt { set; get; }

    // เวลาที่ช่างกดรับงาน ใช้เติมเวลาให้ขั้น "ช่างรับงาน" บนไทม์ไลน์
    public DateTime? AcceptedAt { set; get; }
    public DateTime? ApprovedAt { set; get; }
    public DateTime? StartedAt { set; get; }

    public string? ThumbnailObjectKey { set; get; }
    public int ImageCount { set; get; }
}
