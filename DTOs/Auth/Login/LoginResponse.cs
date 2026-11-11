using System.Text.Json.Serialization;

namespace RoadReport.Api.DTOs;

// DTO ฝั่งขาออกของ POST /api/auth/login
public class LoginResponse
{
    // AccessToken ไม่ถูกส่งออกไปใน JSON (ติด [JsonIgnore] ไว้)
    // Controller หยิบค่านี้ไปใส่ httpOnly cookie แทน แล้ว client จะมองไม่เห็น token เลย
    // ซึ่งเป็นจุดประสงค์ทั้งหมดของการใช้ cookie: ถ้า JavaScript อ่าน token ไม่ได้
    // สคริปต์แปลกปลอมที่หลุดเข้ามาในหน้าเว็บ (XSS) ก็ขโมย token ออกไปไม่ได้
    [JsonIgnore]
    public string AccessToken { set; get; } = string.Empty;

    // ส่ง ExpiresAt ออกไปด้วยเพื่อให้ฝั่งหน้าเว็บรู้ว่าจะต้องให้ผู้ใช้ login ใหม่เมื่อไร
    // (อ่านค่าหมดอายุจากตัว cookie เองไม่ได้ เพราะเป็น httpOnly)
    public DateTime ExpiresAt { set; get; }

    public int UserId { set; get; }
    public string Name { set; get; } = string.Empty;
    public string Email { set; get; } = string.Empty;
    public string Role { set; get; } = string.Empty;
}
