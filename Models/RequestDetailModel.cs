namespace RoadReport.Api.Models;

// Model = หน้าตาแถวแรกที่ได้จาก SP REQUESTS_DETAIL_Q (result set ที่ 1)
// ใช้ภายในเท่านั้น ส่งออก API ให้ใช้ RequestDetailResponse แทน
public class RequestDetailModel
{
    public int Id { set; get; }
    public string Code { set; get; } = string.Empty;

    public int UserId { set; get; }
    public string? ReporterName { set; get; }

    // SP คืนค่านี้เฉพาะตอน role เป็น Admin นอกนั้นเป็น null
    public string? ReporterPhone { set; get; }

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
}
