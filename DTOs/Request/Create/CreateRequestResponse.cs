namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาออกของ POST /api/request
// ตั้งชื่อฟิลด์ให้ตรงกับ interface RepairRequest ที่ Angular มีอยู่แล้วใน mock-data.ts
// (System.Text.Json แปลงเป็น camelCase ให้อัตโนมัติ)
public class CreateRequestResponse
{
    public int Id { set; get; }
    public int UserId { set; get; }
    public int? TechnicianId { set; get; }
    public string Title { set; get; } = string.Empty;
    public string? Description { set; get; }
    public decimal Latitude { set; get; }
    public decimal Longitude { set; get; }
    public string Status { set; get; } = string.Empty;
    public string? Priority { set; get; }
    public DateTime CreatedAt { set; get; }
    public DateTime? CompletedAt { set; get; }

    public List<RequestImageResponse> Images { set; get; } = [];
}
