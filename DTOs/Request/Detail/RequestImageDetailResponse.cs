namespace RoadReport.Api.DTOs;

// รูปหนึ่งใบในหน้ารายละเอียด
//
// แยกจาก RequestImageResponse (ที่ใช้ตอบ POST /api/request) เพราะตัวนั้นไม่มี
// ImageId กับ UploadedAt — SP ตอนสร้างคำร้องไม่ได้คืนสองค่านี้มา
// ถ้าเอาไปเพิ่มในตัวเดิม response ของ POST จะมี imageId: 0 ซึ่งโกหก client
public class RequestImageDetailResponse
{
    public int ImageId { set; get; }

    // ค่าที่เก็บจริงใน DB (คอลัมน์ request_images.object_key)
    public string ObjectKey { set; get; } = string.Empty;

    // URL เต็มประกอบตอนตอบกลับ ไม่ได้เก็บลง DB เพราะ host/port เปลี่ยนได้
    public string ImageUrl { set; get; } = string.Empty;

    // "before" หรือ "after" — หน้าช่างใช้แยกเป็นสอง section
    public string Stage { set; get; } = string.Empty;

    public DateTime UploadedAt { set; get; }
}
