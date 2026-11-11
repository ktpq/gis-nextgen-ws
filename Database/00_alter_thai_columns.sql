-- แก้คอลัมน์ที่ต้องเก็บภาษาไทยจาก varchar -> nvarchar
--
-- ทำไมต้องแก้:
--   collation ของ DB นี้คือ SQL_Latin1_General_CP1_CI_AS
--   varchar เก็บได้แค่ตัวอักษรที่อยู่ใน codepage ของ collation นั้น ซึ่งไม่มีภาษาไทย
--   ผลคือชื่อไทยถูกเขียนลงเป็น '?????' ตั้งแต่ตอน INSERT และกู้คืนไม่ได้
--   nvarchar เก็บเป็น Unicode (UTF-16) จึงรองรับทุกภาษาโดยไม่ขึ้นกับ collation
--
-- คอลัมน์ที่เป็น ASCII ล้วน (email, password_hash, phone, role, status, priority, stage, image_url)
-- ปล่อยเป็น varchar ต่อไปได้ เพราะ nvarchar กินพื้นที่เป็น 2 เท่าโดยไม่ได้ประโยชน์

ALTER TABLE dbo.users    ALTER COLUMN name  nvarchar(100) NOT NULL;
GO

ALTER TABLE dbo.requests ALTER COLUMN title nvarchar(150) NOT NULL;
GO
