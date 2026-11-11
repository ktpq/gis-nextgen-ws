SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_ACCEPT_U : ช่างกดรับงานจากคิว
--
-- @PO_RESULT_CODE บอกฝั่ง API ว่าควรตอบ HTTP อะไร
--   'OK'        -> 200
--   'NOT_FOUND' -> 404  ไม่มีคำร้องใบนี้
--   'CONFLICT'  -> 409  มีคนรับไปแล้ว หรือสถานะไม่ใช่ InProgress
-- ใช้ค่านี้แทนการให้ API เดาจากข้อความไทย ซึ่งจะพังทันทีที่มีคนแก้คำ
CREATE OR ALTER PROC [dbo].[REQUESTS_ACCEPT_U]
    @PI_REQUEST_ID     int,
    @PI_USER_ID        int,

    @PO_RESULT_CODE    varchar(20)   OUTPUT,
    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_RESULT_CODE  = 'OK';
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        ----------------------------------------------------------------
        -- จุดสำคัญที่สุดของ SP ตัวนี้: กันช่างสองคนแย่งงานใบเดียวกัน
        --
        -- ห้ามเขียนแบบ "SELECT เช็คก่อน แล้วค่อย UPDATE"
        --   IF (SELECT technician_id ...) IS NULL   <- ช่าง A กับ B ผ่านตรงนี้ทั้งคู่
        --       UPDATE ...                          <- คนหลังทับงานของคนแรก
        -- ระหว่างสองคำสั่งมีช่องให้ connection อื่นแทรกได้
        --
        -- เขียนเงื่อนไขไว้ใน WHERE ของ UPDATE เลย
        -- UPDATE คำสั่งเดียวเป็น atomic SQL Server ล็อกแถวให้เอง
        -- คนที่มาทีหลังจะได้ @@ROWCOUNT = 0 แน่นอน
        ----------------------------------------------------------------
        UPDATE dbo.requests
        SET    technician_id = @PI_USER_ID,
               accepted_at   = SYSUTCDATETIME()
        WHERE  id = @PI_REQUEST_ID
           AND status = 'InProgress'
           AND technician_id IS NULL;

        IF @@ROWCOUNT = 1
            RETURN;

        ----------------------------------------------------------------
        -- อัปเดตไม่ติด แยกสาเหตุเพื่อตอบ HTTP ให้ถูก
        ----------------------------------------------------------------
        IF NOT EXISTS (SELECT 1 FROM dbo.requests WHERE id = @PI_REQUEST_ID)
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'NOT_FOUND';
            SET @PO_STATUS_MSG   = N'ไม่พบคำร้องที่ระบุ';
            SET @PO_ERROR_DETAIL = CONCAT(N'Accept: request id ', @PI_REQUEST_ID, N' not found');
            RETURN;
        END

        SET @PO_STATUS      = 0;
        SET @PO_RESULT_CODE = 'CONFLICT';

        IF EXISTS (SELECT 1 FROM dbo.requests WHERE id = @PI_REQUEST_ID AND technician_id IS NOT NULL)
        BEGIN
            SET @PO_STATUS_MSG   = N'งานนี้มีช่างรับไปแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Accept: request id ', @PI_REQUEST_ID, N' already has a technician');
        END
        ELSE
        BEGIN
            SET @PO_STATUS_MSG   = N'งานนี้ยังไม่พร้อมให้รับ';
            SET @PO_ERROR_DETAIL = CONCAT(N'Accept: request id ', @PI_REQUEST_ID, N' is not in InProgress state');
        END
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_RESULT_CODE  = 'ERROR';
        SET @PO_STATUS_MSG   = N'ไม่สามารถรับงานได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
