-- เปลี่ยนชื่อ request_images.image_url -> object_key
--
-- ทำไมถึงเปลี่ยน:
--   เราเก็บ "key ของ object ใน MinIO" (เช่น requests/2026/11/11/3f9a....jpg)
--   ไม่ได้เก็บ URL เต็ม เพราะ URL เต็มฝัง host/port/bucket ไว้ในทุกแถว
--   วันที่ย้าย MinIO ไปอีกเครื่อง เปลี่ยนพอร์ต หรือย้ายขึ้น S3 จะต้องไล่ UPDATE ทั้งตาราง
--   ฝั่ง API ค่อยประกอบ URL เต็มตอนอ่าน จาก Minio:PublicBaseUrl + Bucket + object_key
--
--   ถ้าคงชื่อ image_url ไว้ทั้งที่ข้างในเก็บ key คนมาอ่านทีหลังจะเอาไปใส่ <img src> ตรง ๆ แล้วพัง
--
-- หมายเหตุ: คอลัมน์นี้เป็น varchar เก็บภาษาไทยไม่ได้ (collation เป็น Latin1)
--   เพราะงั้นฝั่ง C# ต้อง generate key จาก GUID ห้ามเอาชื่อไฟล์เดิมของผู้ใช้มาใช้

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.request_images') AND name = 'image_url'
)
BEGIN
    EXEC sp_rename 'dbo.request_images.image_url', 'object_key', 'COLUMN';
    PRINT 'renamed: request_images.image_url -> object_key';
END
ELSE
BEGIN
    PRINT 'skipped: column image_url not found (renamed already?)';
END
GO
