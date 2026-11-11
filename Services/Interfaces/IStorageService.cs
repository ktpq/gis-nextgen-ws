namespace RoadReport.Api.Services;

public interface IStorageService
{
    // สร้าง bucket ถ้ายังไม่มี + ตั้ง policy ให้อ่านไฟล์ได้แบบสาธารณะ
    // เรียกครั้งเดียวตอนแอปเริ่มทำงาน
    Task EnsureBucketAsync(CancellationToken cancellationToken = default);

    // อัปไฟล์ขึ้น storage แล้วคืน "object key" (ที่อยู่ของไฟล์ภายใน bucket)
    // ไม่ได้คืน URL เต็ม เพราะ key คือสิ่งที่เก็บลง DB
    Task<string> UploadAsync(IFormFile file, string contentType, CancellationToken cancellationToken = default);

    // ลบไฟล์ ใช้ตอนต้องเก็บกวาดไฟล์ที่อัปไปแล้วแต่เขียน DB ไม่สำเร็จ
    Task DeleteAsync(string objectKey, CancellationToken cancellationToken = default);

    // ประกอบ object key เป็น URL เต็มสำหรับส่งให้ client
    // แยกออกมาเป็นเมธอดเพราะ DB เก็บแค่ key ตัว host/bucket มาจาก config
    string BuildPublicUrl(string objectKey);
}
