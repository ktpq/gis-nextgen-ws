namespace RoadReport.Api.DTOs;

// ประวัติการเปลี่ยนสถานะหนึ่งรายการ ใช้วาดไทม์ไลน์
public class StatusHistoryResponse
{
    public int HistoryId { set; get; }

    // สถานะดิบ 4 ค่าตามที่บันทึกไว้ (Submitted / InProgress / Completed / Cancelled)
    public string Status { set; get; } = string.Empty;

    public int ChangedBy { set; get; }
    public string? ChangedByName { set; get; }

    // บทบาทของคนที่เปลี่ยน ช่วยให้แยก "แอดมินอนุมัติ" ออกจาก "ช่างเริ่มงาน" ได้
    // ทั้งสองแถวเป็น status = InProgress เหมือนกัน ต่างกันแค่คนทำ
    public string? ChangedByRole { set; get; }

    public DateTime ChangedAt { set; get; }
    public string? Comment { set; get; }
}
