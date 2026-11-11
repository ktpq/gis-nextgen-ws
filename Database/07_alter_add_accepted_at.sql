-- เพิ่มคอลัมน์ accepted_at ในตาราง requests
--
-- ทำไมต้องมีคอลัมน์นี้:
--   ตอนช่างกดรับงาน ระบบแค่ UPDATE technician_id ไม่ได้บันทึกเวลาไว้ที่ไหนเลย
--   ไทม์ไลน์ขั้น "ช่างรับงาน" จึงโชว์แค่ชื่อช่างโดยไม่มีเวลากำกับ
--
-- ทำไมไม่ insert status_history แทน (ซึ่งดูเหมือนจะง่ายกว่าเพราะไม่ต้องแก้ schema):
--   สูตรปัจจุบันของ displayStatus นิยามว่า
--     started_at = แถว InProgress แถวแรกที่ changed_by = ช่างที่ถืองานอยู่
--     accepted   = มีช่างแล้ว แต่ started_at ยังว่าง
--     inProgress = started_at มีค่าแล้ว
--   ถ้าตอนรับงาน insert แถว InProgress โดยช่างคนนั้น started_at จะมีค่าทันที
--   สถานะ accepted จะไม่มีวันเกิดขึ้นเลย -> ปุ่ม "เริ่มงาน" ในหน้าช่างจะใช้ไม่ได้ทั้งหน้า

IF NOT EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.requests') AND name = 'accepted_at'
)
BEGIN
    ALTER TABLE dbo.requests ADD accepted_at datetime2 NULL;
    PRINT 'added: requests.accepted_at';
END
ELSE
BEGIN
    PRINT 'skipped: requests.accepted_at already exists';
END
GO
