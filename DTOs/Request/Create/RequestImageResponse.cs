namespace RoadReport.Api.DTOs;

// รูปหนึ่งใบที่แนบมากับคำร้อง
public class RequestImageResponse
{
    // ค่าที่เก็บจริงใน DB (คอลัมน์ request_images.object_key)
    public string ObjectKey { set; get; } = string.Empty;

    // URL เต็มที่ประกอบจาก Minio:PublicBaseUrl + bucket + objectKey ตอนตอบกลับ
    // ไม่ได้เก็บลง DB เพราะ URL ผูกกับ host/port ซึ่งเปลี่ยนได้
    public string ImageUrl { set; get; } = string.Empty;

    public string Stage { set; get; } = "before";
}
