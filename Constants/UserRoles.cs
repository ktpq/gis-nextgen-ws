namespace RoadReport.Api.Constants;

// ค่าของคอลัมน์ users.role ซึ่งถูกอ้างถึงหลายที่: JwtTokenService, stored procedure และ [Authorize(Roles)]
//
// รวมไว้เป็น const เพื่อให้พิมพ์ผิดแล้วคอมไพล์ไม่ผ่าน
// ถ้าปล่อยเป็นสตริงลอย พิมพ์ "Techncian" ตกหล่นไปตัวเดียวจะไม่มี error อะไรเลย
// แต่ทุกคนจะโดน 403 เงียบ ๆ เพราะไม่มี role ไหน match
public static class UserRoles
{
    public const string User = "User";
    public const string Admin = "Admin";
    public const string Technician = "Technician";
}
