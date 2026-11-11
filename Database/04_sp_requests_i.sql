SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- REQUESTS_I : citizen สร้างคำร้องแจ้งซ่อมใหม่ พร้อมแนบรูป
--
-- SP ตัวนี้เขียน 3 ตารางในครั้งเดียว: requests -> request_images -> status_history
-- จึงเป็นตัวแรกของโปรเจกต์ที่ต้องใช้ transaction (USER_REGISTER_I แตะตารางเดียวเลยไม่ต้อง)
-- ถ้า status_history พังหลังจาก requests สำเร็จไปแล้ว จะได้คำร้องที่ไม่มีประวัติสถานะ
--
-- @PI_IMAGE_KEYS รับเป็น JSON array ของ string เช่น
--   ["requests/2026/11/11/aaa.jpg","requests/2026/11/11/bbb.jpg"]
-- รูปจาก citizen เป็น stage = before เสมอ เลยไม่ต้องส่ง stage มาด้วย
--
-- ตัว key ถูกสร้างและอัปขึ้น MinIO โดยฝั่ง C# ไปแล้วก่อนเรียก SP นี้
-- (อัปรูปก่อนเขียน DB เพราะ MinIO กับ SQL Server ทำ transaction ร่วมกันไม่ได้
--  ถ้าพังกลางทางจะเหลือแค่ไฟล์ขยะที่ไม่มีใครเห็น ดีกว่ามีคำร้องที่ไม่มีรูปโผล่ให้ผู้ใช้)
CREATE OR ALTER PROC [dbo].[REQUESTS_I]
    @PI_USER_ID        int,
    @PI_TITLE          nvarchar(150),
    @PI_DESCRIPTION    nvarchar(max)  = NULL,
    @PI_LATITUDE       decimal(9,6),
    @PI_LONGITUDE      decimal(9,6),
    @PI_IMAGE_KEYS     nvarchar(max)  = NULL,

    @PO_REQUEST_ID     int            OUTPUT,
    @PO_STATUS         int            OUTPUT,
    @PO_STATUS_MSG     nvarchar(max)  OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max)  OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    -- XACT_ABORT ON = ถ้าเจอ error ระหว่าง transaction ให้ยกเลิกทั้งชุดทันที
    -- ไม่ปล่อยให้ค้างครึ่ง ๆ กลาง ๆ จำเป็นเมื่อใช้ BEGIN TRAN คู่กับ TRY/CATCH
    SET XACT_ABORT ON;

    SET @PO_STATUS       = 1;
    SET @PO_REQUEST_ID   = 0;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    DECLARE @IMAGE_COUNT int = 0;

    BEGIN TRY
        ----------------------------------------------------------------
        -- validation (ทำก่อน BEGIN TRAN ทั้งหมด จะได้ไม่ต้อง rollback)
        ----------------------------------------------------------------
        IF ISNULL(@PI_USER_ID, 0) <= 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่พบข้อมูลผู้ใช้';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_USER_ID is required';
            RETURN;
        END

        IF NOT EXISTS (SELECT 1 FROM dbo.users WHERE id = @PI_USER_ID)
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่พบข้อมูลผู้ใช้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: user id ', @PI_USER_ID, N' not found');
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.users WHERE id = @PI_USER_ID AND ISNULL(is_active, 1) = 0)
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'บัญชีนี้ถูกระงับการใช้งาน';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: user id ', @PI_USER_ID, N' is inactive');
            RETURN;
        END

        IF LEN(LTRIM(RTRIM(ISNULL(@PI_TITLE, N'')))) < 5
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'หัวข้อต้องมีอย่างน้อย 5 ตัวอักษร';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_TITLE must be at least 5 characters';
            RETURN;
        END

        IF @PI_LATITUDE IS NULL OR @PI_LATITUDE < -90 OR @PI_LATITUDE > 90
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ค่าละติจูดไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_LATITUDE out of range -> ', ISNULL(CONVERT(nvarchar(50), @PI_LATITUDE), N'NULL'));
            RETURN;
        END

        IF @PI_LONGITUDE IS NULL OR @PI_LONGITUDE < -180 OR @PI_LONGITUDE > 180
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ค่าลองจิจูดไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_LONGITUDE out of range -> ', ISNULL(CONVERT(nvarchar(50), @PI_LONGITUDE), N'NULL'));
            RETURN;
        END

        -- ทำให้ค่าว่างกลายเป็น NULL เพื่อให้เช็คเงื่อนไขข้างล่างง่ายขึ้น
        SET @PI_IMAGE_KEYS = NULLIF(LTRIM(RTRIM(ISNULL(@PI_IMAGE_KEYS, N''))), N'');

        IF @PI_IMAGE_KEYS IS NOT NULL
        BEGIN
            IF ISJSON(@PI_IMAGE_KEYS) <> 1
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_STATUS_MSG   = N'ข้อมูลรูปภาพไม่ถูกต้อง';
                SET @PO_ERROR_DETAIL = N'Validation: @PI_IMAGE_KEYS is not valid JSON';
                RETURN;
            END

            SELECT @IMAGE_COUNT = COUNT(*) FROM OPENJSON(@PI_IMAGE_KEYS);

            IF @IMAGE_COUNT > 5
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_STATUS_MSG   = N'แนบรูปได้สูงสุด 5 รูป';
                SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_IMAGE_KEYS has ', @IMAGE_COUNT, N' items, max 5');
                RETURN;
            END

            IF EXISTS (
                SELECT 1 FROM OPENJSON(@PI_IMAGE_KEYS)
                WHERE LEN(LTRIM(RTRIM(ISNULL([value], N'')))) = 0
                   OR LEN([value]) > 255
            )
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_STATUS_MSG   = N'ข้อมูลรูปภาพไม่ถูกต้อง';
                SET @PO_ERROR_DETAIL = N'Validation: @PI_IMAGE_KEYS contains an empty key or a key longer than 255 characters';
                RETURN;
            END
        END

        ----------------------------------------------------------------
        -- เขียนข้อมูล: 3 ตารางนี้ต้องสำเร็จพร้อมกันทั้งหมด หรือไม่สำเร็จเลย
        ----------------------------------------------------------------
        BEGIN TRANSACTION;

            INSERT INTO dbo.requests (user_id, title, description, latitude, longitude, status)
            VALUES (
                @PI_USER_ID,
                LTRIM(RTRIM(@PI_TITLE)),
                NULLIF(LTRIM(RTRIM(ISNULL(@PI_DESCRIPTION, N''))), N''),
                @PI_LATITUDE,
                @PI_LONGITUDE,
                'Submitted'
            );

            SET @PO_REQUEST_ID = CAST(SCOPE_IDENTITY() AS int);

            IF @PI_IMAGE_KEYS IS NOT NULL
            BEGIN
                INSERT INTO dbo.request_images (request_id, object_key, stage)
                SELECT @PO_REQUEST_ID, LTRIM(RTRIM([value])), 'before'
                FROM OPENJSON(@PI_IMAGE_KEYS);
            END

            INSERT INTO dbo.status_history (request_id, status, changed_by, comment)
            VALUES (
                @PO_REQUEST_ID,
                'Submitted',
                @PI_USER_ID,
                CASE WHEN @IMAGE_COUNT > 0
                     THEN CONCAT(N'ส่งคำร้องใหม่ พร้อมแนบรูป ', @IMAGE_COUNT, N' รูป')
                     ELSE N'ส่งคำร้องใหม่'
                END
            );

        COMMIT TRANSACTION;

        ----------------------------------------------------------------
        -- คืนแถวที่เพิ่งสร้าง (SELECT หลัง COMMIT เสมอ)
        -- ต้อง alias เป็น PascalCase ทุกคอลัมน์ที่มีขีดล่าง
        -- เพราะ Dapper ไม่ข้ามขีดล่างให้ ถ้าไม่ alias ค่าจะเป็น null เงียบ ๆ โดยไม่มี error
        ----------------------------------------------------------------
        SELECT
            id            AS Id,
            user_id       AS UserId,
            technician_id AS TechnicianId,
            title         AS Title,
            description   AS Description,
            latitude      AS Latitude,
            longitude     AS Longitude,
            status        AS Status,
            priority      AS Priority,
            created_at    AS CreatedAt,
            completed_at  AS CompletedAt
        FROM dbo.requests
        WHERE id = @PO_REQUEST_ID;
    END TRY
    BEGIN CATCH
        -- ถ้า error เกิดระหว่าง transaction ต้อง rollback ก่อน ไม่งั้น connection จะค้าง
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;

        SET @PO_STATUS     = 0;
        SET @PO_REQUEST_ID = 0;

        -- 547 = ชน FK หรือ CHECK constraint
        IF ERROR_NUMBER() = 547
            SET @PO_STATUS_MSG = N'ข้อมูลไม่ถูกต้องตามเงื่อนไขของระบบ';
        ELSE
            SET @PO_STATUS_MSG = N'ไม่สามารถบันทึกคำร้องได้';

        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
