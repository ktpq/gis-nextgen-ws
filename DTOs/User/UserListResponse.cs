namespace RoadReport.Api.DTOs;

// ไม่มี page/pageSize เพราะหน้าจอไม่มีการแบ่งหน้า
// และจำนวนบัญชีพนักงานอยู่ในหลักสิบ คืนทั้งหมดในครั้งเดียวได้
public class UserListResponse
{
    public List<UserListItemResponse> Items { set; get; } = [];
    public int TotalCount { set; get; }
}
