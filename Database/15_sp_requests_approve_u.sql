SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_APPROVE_U : แอดมินตรวจสอบคำร้อง ตั้งระดับความสำคัญ แล้วปล่อยงานเข้าคิวช่าง
--
-- SP ตัวนี้คือจุดเชื่อมที่ขาดหายไปของทั้งระบบ
-- ก่อนมีตัวนี้ ไม่มีโค้ดไหนเขียน status = 'InProgress' ลง requests เลย
-- คิวช่าง (REQUESTS_QUEUE_Q กรอง status='InProgress' AND technician_id IS NULL) จึงว่างตลอด
-- ประชาชนแจ้งได้ แต่งานไม่มีวันไปถึงช่าง
--
-- @PO_RESULT_CODE บอกฝั่ง API ว่าควรตอบ HTTP อะไร
--   'OK'        -> 200
--   'NOT_FOUND' -> 404  ไม่มีคำร้องใบนี้
--   'CONFLICT'  -> 409  มีแต่ตรวจสอบไปแล้ว
--   'INVALID'   -> 400  ระดับความสำคัญที่ส่งมาไม่ถูกต้อง
CREATE OR ALTER PROC [dbo].[REQUESTS_APPROVE_U]
    @PI_REQUEST_ID     int,
    @PI_USER_ID        int,            -- id ของแอดมินที่กดอนุมัติ
    @PI_PRIORITY       varchar(20),
    @PI_COMMENT        nvarchar(max) = NULL,

    @PO_RESULT_CODE    varchar(20)   OUTPUT,
    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- แตะ 2 ตารางใน transaction เดียว ถ้าพังกลางทางต้องถอยให้หมด
    -- ไม่งั้นจะได้คำร้องที่สถานะเปลี่ยนแล้วแต่ไม่มีประวัติ ซึ่งทำให้ approved_at เป็น NULL
    SET XACT_ABORT ON;

    SET @PO_STATUS       = 1;
    SET @PO_RESULT_CODE  = 'OK';
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        ----------------------------------------------------------------
        -- ด่าน 1 : ระดับความสำคัญต้องเป็น 1 ใน 4 ค่าที่ระบบรู้จัก
        --
        -- ตรวจซ้ำกับที่ DTO ฝั่ง C# ตรวจไว้แล้ว เพราะ SP ถูกเรียกจากที่อื่นได้
        -- และคอลัมน์ priority เป็น varchar เฉย ๆ ไม่มี CHECK constraint คุมให้
        ----------------------------------------------------------------
        IF @PI_PRIORITY NOT IN ('Low', 'Medium', 'High', 'Critical')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'INVALID';
            SET @PO_STATUS_MSG   = N'ระดับความสำคัญไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT('Approve: invalid priority ''', @PI_PRIORITY, '''');
            RETURN;
        END

        ----------------------------------------------------------------
        -- ข้อความที่จะไปโผล่บนไทม์ไลน์
        -- ไม่ได้ส่งมาก็ประกอบเอง จะได้ไม่มีแถวประวัติที่ว่างเปล่า
        ----------------------------------------------------------------
        DECLARE @COMMENT nvarchar(max) =
            NULLIF(LTRIM(RTRIM(ISNULL(@PI_COMMENT, N''))), N'');

        IF @COMMENT IS NULL
        BEGIN
            DECLARE @PRIORITY_LABEL nvarchar(20) =
                CASE @PI_PRIORITY
                    WHEN 'Low'      THEN N'ไม่เร่งด่วน'
                    WHEN 'Medium'   THEN N'ปานกลาง'
                    WHEN 'High'     THEN N'เร่งด่วน'
                    ELSE                 N'วิกฤต'
                END;

            SET @COMMENT = CONCAT(
                N'ตรวจสอบแล้ว กำหนดความสำคัญ "', @PRIORITY_LABEL,
                N'" และปล่อยงานเข้าคิวช่าง');
        END

        BEGIN TRANSACTION;

        ----------------------------------------------------------------
        -- ด่าน 2 : อนุมัติ
        --
        -- เงื่อนไข status = 'Submitted' อยู่ใน WHERE ไม่ใช่ IF ข้างบน
        -- ด้วยเหตุผลเดียวกับ REQUESTS_ACCEPT_U คือกันสองคนกดพร้อมกัน
        -- ถ้าเช็คด้วย IF ก่อนแล้วค่อย UPDATE แอดมินสองคนจะผ่าน IF ทั้งคู่
        -- แล้วคนหลังเขียน priority ทับคนแรกโดยไม่มีใครรู้
        ----------------------------------------------------------------
        UPDATE dbo.requests
        SET    status   = 'InProgress',
               priority = @PI_PRIORITY
        WHERE  id     = @PI_REQUEST_ID
           AND status = 'Submitted';

        IF @@ROWCOUNT = 0
        BEGIN
            ROLLBACK TRANSACTION;

            SET @PO_STATUS = 0;

            IF NOT EXISTS (SELECT 1 FROM dbo.requests WHERE id = @PI_REQUEST_ID)
            BEGIN
                SET @PO_RESULT_CODE  = 'NOT_FOUND';
                SET @PO_STATUS_MSG   = N'ไม่พบคำร้องที่ระบุ';
                SET @PO_ERROR_DETAIL = CONCAT(N'Approve: request id ', @PI_REQUEST_ID, N' not found');
            END
            ELSE
            BEGIN
                SET @PO_RESULT_CODE  = 'CONFLICT';
                SET @PO_STATUS_MSG   = N'คำร้องนี้ผ่านการตรวจสอบไปแล้ว';
                SET @PO_ERROR_DETAIL = CONCAT(N'Approve: request id ', @PI_REQUEST_ID, N' is not in Submitted state');
            END

            RETURN;
        END

        ----------------------------------------------------------------
        -- ด่าน 3 : เขียนประวัติ
        --
        -- changed_by ต้องเป็น id ของ "แอดมิน" เท่านั้น ห้ามเป็น id ช่างเด็ดขาด
        -- เพราะ REQUESTS_Q คำนวณ started_at จาก
        --     MIN(changed_at) WHERE status='InProgress' AND changed_by = r.technician_id
        -- ถ้าใส่ id ช่าง สถานะจะกระโดดเป็น inProgress ทันทีที่อนุมัติ
        -- ขั้น "ช่างรับงาน" กับปุ่ม "เริ่มงาน" จะหายไปจากระบบทั้งหมด
        --
        -- แถวนี้เองที่ทำให้ approved_at มีค่า (ไม่มีคอลัมน์นี้ในตาราง
        -- ทุก SP คำนวณจาก MIN(changed_at) ของแถว InProgress แถวแรก)
        ----------------------------------------------------------------
        INSERT INTO dbo.status_history (request_id, status, changed_by, comment)
        VALUES (@PI_REQUEST_ID, 'InProgress', @PI_USER_ID, @COMMENT);

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @PO_STATUS       = 0;
        SET @PO_RESULT_CODE  = 'ERROR';
        SET @PO_STATUS_MSG   = N'ไม่สามารถอนุมัติคำร้องได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
