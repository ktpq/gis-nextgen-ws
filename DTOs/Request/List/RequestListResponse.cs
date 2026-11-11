namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาออกของ GET /api/request
public class RequestListResponse
{
    public List<RequestListItemResponse> Items { set; get; } = [];

    public int Page { set; get; }
    public int PageSize { set; get; }

    // ยอดรวมหลังกรองแต่ก่อนตัดหน้า ใช้แสดง "แสดง 1-10 จาก 57 รายการ"
    public int TotalCount { set; get; }

    public int TotalPages { set; get; }
}
