SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_COMPLETE_U : ช่างปิดงาน พร้อมแนบรูปหลังซ่อม
--
-- เขียน 3 ตารางในครั้งเดียว (requests / request_images / status_history) จึงต้องใช้ transaction
-- เหมือน REQUESTS_I
--
-- รูปถูกอัปขึ้น MinIO โดยฝั่ง C# ไปแล้วก่อนเรียก SP นี้ และส่งมาเป็น JSON array ของ object key
-- (อัปก่อนเขียน DB เพราะ MinIO กับ SQL Server ทำ transaction ร่วมกันไม่ได้
--  ถ้าพังกลางทางจะเหลือแค่ไฟล์ขยะที่ไม่มีใครเห็น ดีกว่ามีงานปิดแล้วที่ไม่มีรูป)
CREATE OR ALTER PROC [dbo].[REQUESTS_COMPLETE_U]
    @PI_REQUEST_ID     int,
    @PI_USER_ID        int,
    @PI_SUMMARY        nvarchar(max) = NULL,
    @PI_IMAGE_KEYS     nvarchar(max),

    @PO_RESULT_CODE    varchar(20)   OUTPUT,
    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    SET @PO_STATUS       = 1;
    SET @PO_RESULT_CODE  = 'OK';
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    DECLARE @IMAGE_COUNT int = 0;

    BEGIN TRY
        ----------------------------------------------------------------
        -- validation (ทำก่อน BEGIN TRAN ทั้งหมด จะได้ไม่ต้อง rollback)
        ----------------------------------------------------------------
        IF NOT EXISTS (
            SELECT 1 FROM dbo.requests
            WHERE id = @PI_REQUEST_ID AND technician_id = @PI_USER_ID
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'NOT_FOUND';
            SET @PO_STATUS_MSG   = N'ไม่พบงานที่ระบุ';
            SET @PO_ERROR_DETAIL = CONCAT(N'Complete: request ', @PI_REQUEST_ID, N' is not assigned to user ', @PI_USER_ID);
            RETURN;
        END

        IF NOT EXISTS (
            SELECT 1 FROM dbo.requests
            WHERE id = @PI_REQUEST_ID AND status = 'InProgress'
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'งานนี้ปิดหรือถูกยกเลิกไปแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Complete: request ', @PI_REQUEST_ID, N' is not in InProgress state');
            RETURN;
        END

        -- ต้องกดเริ่มงานก่อนถึงจะปิดได้ (ตรงกับหน้าจอที่ล็อกกล่องปิดงานไว้จนกว่าจะกดเริ่ม)
        IF NOT EXISTS (
            SELECT 1 FROM dbo.status_history
            WHERE request_id = @PI_REQUEST_ID
              AND status = 'InProgress'
              AND changed_by = @PI_USER_ID
        )
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'ต้องกดเริ่มงานก่อนจึงจะปิดงานได้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Complete: request ', @PI_REQUEST_ID, N' has not been started by user ', @PI_USER_ID);
            RETURN;
        END

        SET @PI_IMAGE_KEYS = NULLIF(LTRIM(RTRIM(ISNULL(@PI_IMAGE_KEYS, N''))), N'');

        IF @PI_IMAGE_KEYS IS NULL OR ISJSON(@PI_IMAGE_KEYS) <> 1
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'INVALID';
            SET @PO_STATUS_MSG   = N'ต้องแนบรูปหลังซ่อมอย่างน้อย 1 รูป';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_IMAGE_KEYS is missing or not valid JSON';
            RETURN;
        END

        SELECT @IMAGE_COUNT = COUNT(*) FROM OPENJSON(@PI_IMAGE_KEYS);

        IF @IMAGE_COUNT = 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'INVALID';
            SET @PO_STATUS_MSG   = N'ต้องแนบรูปหลังซ่อมอย่างน้อย 1 รูป';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_IMAGE_KEYS is an empty array';
            RETURN;
        END

        IF @IMAGE_COUNT > 5
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'INVALID';
            SET @PO_STATUS_MSG   = N'แนบรูปได้สูงสุด 5 รูป';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_IMAGE_KEYS has ', @IMAGE_COUNT, N' items, max 5');
            RETURN;
        END

        ----------------------------------------------------------------
        -- เขียนข้อมูล: 3 ตารางนี้ต้องสำเร็จพร้อมกันทั้งหมด หรือไม่สำเร็จเลย
        ----------------------------------------------------------------
        DECLARE @NOW datetime2 = SYSUTCDATETIME();

        BEGIN TRANSACTION;

            -- ใส่เงื่อนไขซ้ำใน WHERE อีกรอบ เผื่อมีใครปิดงานนี้ไปก่อนระหว่างที่เรากำลัง validate อยู่
            UPDATE dbo.requests
            SET    status       = 'Completed',
                   completed_at = @NOW
            WHERE  id = @PI_REQUEST_ID
               AND technician_id = @PI_USER_ID
               AND status = 'InProgress';

            IF @@ROWCOUNT = 0
            BEGIN
                ROLLBACK TRANSACTION;
                SET @PO_STATUS       = 0;
                SET @PO_RESULT_CODE  = 'CONFLICT';
                SET @PO_STATUS_MSG   = N'งานนี้ปิดหรือถูกยกเลิกไปแล้ว';
                SET @PO_ERROR_DETAIL = CONCAT(N'Complete: request ', @PI_REQUEST_ID, N' changed state during the operation');
                RETURN;
            END

            INSERT INTO dbo.request_images (request_id, object_key, stage)
            SELECT @PI_REQUEST_ID, LTRIM(RTRIM([value])), 'after'
            FROM OPENJSON(@PI_IMAGE_KEYS);

            INSERT INTO dbo.status_history (request_id, status, changed_by, changed_at, comment)
            VALUES (
                @PI_REQUEST_ID,
                'Completed',
                @PI_USER_ID,
                @NOW,
                COALESCE(
                    NULLIF(LTRIM(RTRIM(ISNULL(@PI_SUMMARY, N''))), N''),
                    CONCAT(N'ปิดงานพร้อมแนบรูปหลังซ่อม ', @IMAGE_COUNT, N' รูป')
                )
            );

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @PO_STATUS       = 0;
        SET @PO_RESULT_CODE  = 'ERROR';
        SET @PO_STATUS_MSG   = N'ไม่สามารถปิดงานได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
