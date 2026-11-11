namespace RoadReport.Api.Models;

// result set ที่ 3 ของ REQUESTS_DETAIL_Q
// ChangedByName/ChangedByRole มาจากการ join users เข้ากับ status_history.changed_by
// ไทม์ไลน์ฝั่งหน้าจอพิมพ์ว่า "ชื่อ · บทบาท" ใต้แต่ละขั้น
public class StatusHistoryModel
{
    public int HistoryId { set; get; }
    public string Status { set; get; } = string.Empty;
    public int ChangedBy { set; get; }
    public string? ChangedByName { set; get; }
    public string? ChangedByRole { set; get; }
    public DateTime ChangedAt { set; get; }
    public string? Comment { set; get; }
}
