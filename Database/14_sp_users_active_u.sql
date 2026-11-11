SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- USERS_ACTIVE_U : เปิด/ปิดการใช้งานบัญชีพนักงาน
--
-- ปุ่ม "ลบ" ในหน้าจอเรียก SP นี้ด้วย @PI_IS_ACTIVE = 0
-- ข้อความยืนยันในหน้าจอเขียนว่า "การลบจะทำให้บัญชีนี้เข้าสู่ระบบไม่ได้อีก" ซึ่งตรงกับสิ่งที่เกิดขึ้นจริง
--
-- ไม่ลบแถวทิ้งเพราะมี FK 3 เส้นชี้มาที่ users แบบ NO_ACTION
-- (requests.user_id, requests.technician_id, status_history.changed_by)
-- ลบจริงจะติด error 547 ทันทีที่คนนั้นเคยแจ้งเรื่อง เคยรับงาน หรือเคยเปลี่ยนสถานะ
--
-- ฝั่ง login เช็ค is_active อยู่แล้ว ปิดแล้วจึงเข้าระบบไม่ได้ทันที
CREATE OR ALTER PROC [dbo].[USERS_ACTIVE_U]
    @PI_TARGET_ID      int,
    @PI_ACTOR_ID       int,
    @PI_IS_ACTIVE      bit,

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
        DECLARE @CURRENT_ROLE varchar(20);

        SELECT @CURRENT_ROLE = role
        FROM dbo.users
        WHERE id = @PI_TARGET_ID;

        ----------------------------------------------------------------
        -- ด่าน 1: ต้องมีคนนี้จริง และต้องเป็นบัญชีพนักงาน
        ----------------------------------------------------------------
        IF @CURRENT_ROLE IS NULL OR @CURRENT_ROLE = 'User'
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'NOT_FOUND';
            SET @PO_STATUS_MSG   = N'ไม่พบบัญชีที่ระบุ';
            SET @PO_ERROR_DETAIL = CONCAT(N'SetActive: user id ', @PI_TARGET_ID, N' not found or is a citizen account');
            RETURN;
        END

        -- การเปิดบัญชีกลับไม่มีอะไรต้องกัน ข้ามด่านที่เหลือไปได้เลย
        IF @PI_IS_ACTIVE = 1
        BEGIN
            UPDATE dbo.users SET is_active = 1 WHERE id = @PI_TARGET_ID;
            RETURN;
        END

        ----------------------------------------------------------------
        -- ด่าน 2: ปิดบัญชีตัวเองไม่ได้
        -- ปิดแล้วจะล็อกเอาต์ตัวเองออกจากระบบและเข้ากลับมาแก้ไม่ได้
        ----------------------------------------------------------------
        IF @PI_TARGET_ID = @PI_ACTOR_ID
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'ปิดการใช้งานบัญชีของตัวเองไม่ได้';
            SET @PO_ERROR_DETAIL = CONCAT(N'SetActive: actor ', @PI_ACTOR_ID, N' attempted to deactivate own account');
            RETURN;
        END

        ----------------------------------------------------------------
        -- ด่าน 3: ต้องเหลือแอดมินที่ใช้งานได้อย่างน้อย 1 คนเสมอ
        ----------------------------------------------------------------
        IF @CURRENT_ROLE = 'Admin'
        BEGIN
            IF (SELECT COUNT(*) FROM dbo.users
                WHERE role = 'Admin' AND ISNULL(is_active, 1) = 1 AND id <> @PI_TARGET_ID) = 0
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_RESULT_CODE  = 'CONFLICT';
                SET @PO_STATUS_MSG   = N'ต้องเหลือแอดมินที่ใช้งานได้อย่างน้อย 1 คน';
                SET @PO_ERROR_DETAIL = N'SetActive: this change would leave the system with no active admin';
                RETURN;
            END
        END

        ----------------------------------------------------------------
        -- ด่าน 4: ปิดบัญชีช่างที่ยังถืองานค้างอยู่ไม่ได้
        -- งานจะค้างโดยไม่มีคนทำและไม่มีใครรับต่อได้ เพราะมีช่างถืออยู่แล้ว
        ----------------------------------------------------------------
        IF @CURRENT_ROLE = 'Technician'
        BEGIN
            DECLARE @ACTIVE_JOBS int = (
                SELECT COUNT(*) FROM dbo.requests
                WHERE technician_id = @PI_TARGET_ID AND status = 'InProgress'
            );

            IF @ACTIVE_JOBS > 0
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_RESULT_CODE  = 'CONFLICT';
                SET @PO_STATUS_MSG   = CONCAT(N'ช่างคนนี้ยังมีงานค้างอยู่ ', @ACTIVE_JOBS, N' งาน');
                SET @PO_ERROR_DETAIL = CONCAT(N'SetActive: technician ', @PI_TARGET_ID, N' still has ', @ACTIVE_JOBS, N' in-progress jobs');
                RETURN;
            END
        END

        UPDATE dbo.users SET is_active = 0 WHERE id = @PI_TARGET_ID;
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_RESULT_CODE  = 'ERROR';
        SET @PO_STATUS_MSG   = N'ไม่สามารถเปลี่ยนสถานะบัญชีได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
