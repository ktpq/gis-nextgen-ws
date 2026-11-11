namespace RoadReport.Api.Models;

// แถวที่ SP USER_REGISTER_I คืนหลังสร้างผู้ใช้สำเร็จ
// คอลัมน์แรกชื่อ UserId ไม่ใช่ Id จึงใช้ UserListModel ร่วมกันไม่ได้
public class CreatedUserModel
{
    public int UserId { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;
    public string? Phone { set; get; }
    public string Role { set; get; } = string.Empty;
    public DateTime CreatedAt { set; get; }
}
