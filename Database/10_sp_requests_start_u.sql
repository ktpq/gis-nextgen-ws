SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_START_U : ช่างกดเริ่มงาน
--
-- ไม่ได้แก้ requests.status เลย (เป็น 'InProgress' อยู่แล้วตั้งแต่แอดมินอนุมัติ)
-- สิ่งที่ทำคือ insert แถวใหม่ลง status_history โดย changed_by = ช่างที่ถืองานอยู่
-- ซึ่งเป็นตัวที่ทำให้ started_at มีค่า แล้ว displayStatus เปลี่ยนจาก accepted เป็น inProgress
CREATE OR ALTER PROC [dbo].[REQUESTS_START_U]
    @PI_REQUEST_ID     int,
    @PI_USER_ID        int,
    @PI_COMMENT        nvarchar(max) = NULL,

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
        -- ต้องเป็นงานของช่างคนนี้เท่านั้น
        -- ไม่พบ กับ ไม่ใช่งานของฉัน ตอบเหมือนกัน (404) จะได้ไม่บอกว่า id ไหนมีจริง
        ----------------------------------------------------------------
        IF NOT EXISTS (
            SELECT 1 FROM dbo.requests
            WHERE id = @PI_REQUEST_ID AND technician_id = @PI_USER_ID
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'NOT_FOUND';
            SET @PO_STATUS_MSG   = N'ไม่พบงานที่ระบุ';
            SET @PO_ERROR_DETAIL = CONCAT(N'Start: request ', @PI_REQUEST_ID, N' is not assigned to user ', @PI_USER_ID);
            RETURN;
        END

        -- ปิดงานไปแล้วหรือถูกยกเลิก จะเริ่มงานไม่ได้
        IF NOT EXISTS (
            SELECT 1 FROM dbo.requests
            WHERE id = @PI_REQUEST_ID AND status = 'InProgress'
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'งานนี้ปิดหรือถูกยกเลิกไปแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Start: request ', @PI_REQUEST_ID, N' is not in InProgress state');
            RETURN;
        END

        -- กันกดเริ่มซ้ำ: ถ้ามีแถว InProgress ที่ช่างคนนี้บันทึกไว้แล้ว แปลว่าเริ่มไปแล้ว
        IF EXISTS (
            SELECT 1 FROM dbo.status_history
            WHERE request_id = @PI_REQUEST_ID
              AND status = 'InProgress'
              AND changed_by = @PI_USER_ID
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'งานนี้เริ่มไปแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Start: request ', @PI_REQUEST_ID, N' already started by user ', @PI_USER_ID);
            RETURN;
        END

        INSERT INTO dbo.status_history (request_id, status, changed_by, comment)
        VALUES (
            @PI_REQUEST_ID,
            'InProgress',
            @PI_USER_ID,
            NULLIF(LTRIM(RTRIM(ISNULL(@PI_COMMENT, N''))), N'')
        );
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_RESULT_CODE  = 'ERROR';
        SET @PO_STATUS_MSG   = N'ไม่สามารถเริ่มงานได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
