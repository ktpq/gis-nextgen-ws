namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาออกของ GET /api/request/{id}
// ฟิลด์ของตัวคำร้องใช้ชุดเดียวกับ RequestListItemResponse เพื่อให้ frontend ใช้ type ร่วมกันได้
public class RequestDetailResponse
{
    public int Id { set; get; }
    public string Code { set; get; } = string.Empty;

    public int UserId { set; get; }
    public string? ReporterName { set; get; }

    // เป็น null ถ้า role ไม่ใช่ Admin — ไม่ใช่แค่ซ่อนที่ UI แต่ไม่ส่งออกมาเลย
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

    // รูปทุก stage เรียง before ก่อน after
    public List<RequestImageDetailResponse> Images { set; get; } = [];

    // ประวัติเรียงเก่า -> ใหม่
    public List<StatusHistoryResponse> History { set; get; } = [];
}
