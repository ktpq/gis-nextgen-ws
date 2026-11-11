SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- USERS_U : แอดมินแก้ไขบัญชีพนักงาน (ชื่อ / เบอร์ / อีเมล / บทบาท)
--
-- @PI_ACTOR_ID คือแอดมินที่กดมา (อ่านจาก JWT) ใช้กันไม่ให้ทำกับตัวเองในทางที่ย้อนกลับไม่ได้
--
-- ด่านทั้งหมดเช็คให้ครบก่อน แล้วค่อย UPDATE ทีเดียว
CREATE OR ALTER PROC [dbo].[USERS_U]
    @PI_TARGET_ID      int,
    @PI_ACTOR_ID       int,
    @PI_NAME           nvarchar(100),
    @PI_EMAIL          varchar(100),
    @PI_PHONE          varchar(20),
    @PI_ROLE           varchar(20),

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
        SET @PI_NAME  = LTRIM(RTRIM(ISNULL(@PI_NAME, N'')));
        SET @PI_EMAIL = LTRIM(RTRIM(ISNULL(@PI_EMAIL, '')));
        SET @PI_PHONE = LTRIM(RTRIM(ISNULL(@PI_PHONE, '')));

        IF @PI_ROLE NOT IN ('Admin', 'Technician')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'INVALID';
            SET @PO_STATUS_MSG   = N'เปลี่ยนเป็นบทบาทนี้ไม่ได้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_ROLE must be Admin or Technician but got ', @PI_ROLE);
            RETURN;
        END

        DECLARE @CURRENT_ROLE varchar(20), @CURRENT_ACTIVE bit;

        SELECT @CURRENT_ROLE = role, @CURRENT_ACTIVE = ISNULL(is_active, 1)
        FROM dbo.users
        WHERE id = @PI_TARGET_ID;

        ----------------------------------------------------------------
        -- ด่าน 1: ต้องมีคนนี้จริง และต้องเป็นบัญชีพนักงาน
        -- ประชาชนไม่ได้อยู่ในความดูแลของหน้านี้ ตอบ NOT_FOUND เหมือนไม่มีตัวตน
        ----------------------------------------------------------------
        IF @CURRENT_ROLE IS NULL OR @CURRENT_ROLE = 'User'
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'NOT_FOUND';
            SET @PO_STATUS_MSG   = N'ไม่พบบัญชีที่ระบุ';
            SET @PO_ERROR_DETAIL = CONCAT(N'Update: user id ', @PI_TARGET_ID, N' not found or is a citizen account');
            RETURN;
        END

        ----------------------------------------------------------------
        -- ด่าน 2: แอดมินเปลี่ยนบทบาทตัวเองไม่ได้
        -- ถ้าปล่อยให้ลดตัวเองเป็นช่าง จะเข้าหน้าจัดการผู้ใช้ไม่ได้อีกและแก้กลับเองไม่ได้
        ----------------------------------------------------------------
        IF @PI_TARGET_ID = @PI_ACTOR_ID AND @PI_ROLE <> @CURRENT_ROLE
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'เปลี่ยนบทบาทของตัวเองไม่ได้';
            SET @PO_ERROR_DETAIL = CONCAT(N'Update: actor ', @PI_ACTOR_ID, N' attempted to change own role');
            RETURN;
        END

        ----------------------------------------------------------------
        -- ด่าน 3: ต้องเหลือแอดมินที่ใช้งานได้อย่างน้อย 1 คนเสมอ
        -- ถ้าหมด จะไม่มีใครเข้าหน้าจัดการผู้ใช้ได้อีกเลยทั้งระบบ แก้ได้แค่ผ่าน SQL โดยตรง
        ----------------------------------------------------------------
        IF @CURRENT_ROLE = 'Admin' AND @PI_ROLE <> 'Admin' AND @CURRENT_ACTIVE = 1
        BEGIN
            IF (SELECT COUNT(*) FROM dbo.users
                WHERE role = 'Admin' AND ISNULL(is_active, 1) = 1 AND id <> @PI_TARGET_ID) = 0
            BEGIN
                SET @PO_STATUS       = 0;
                SET @PO_RESULT_CODE  = 'CONFLICT';
                SET @PO_STATUS_MSG   = N'ต้องเหลือแอดมินที่ใช้งานได้อย่างน้อย 1 คน';
                SET @PO_ERROR_DETAIL = N'Update: this change would leave the system with no active admin';
                RETURN;
            END
        END

        ----------------------------------------------------------------
        -- ด่าน 4: ย้ายบทบาทช่างที่ยังถืองานค้างอยู่ไม่ได้
        -- หน้าจอ disable ปุ่มไว้แล้ว แต่ปุ่มกันแค่คนที่กดผ่านหน้าจอ ไม่ได้กันคนที่ยิง API ตรง
        ----------------------------------------------------------------
        IF @CURRENT_ROLE = 'Technician' AND @PI_ROLE <> 'Technician'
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
                SET @PO_ERROR_DETAIL = CONCAT(N'Update: technician ', @PI_TARGET_ID, N' still has ', @ACTIVE_JOBS, N' in-progress jobs');
                RETURN;
            END
        END

        ----------------------------------------------------------------
        -- ด่าน 5: อีเมลใหม่ต้องไม่ชนคนอื่น
        -- เงื่อนไข id <> @PI_TARGET_ID สำคัญมาก ไม่งั้นแค่แก้ชื่อโดยไม่แตะอีเมล
        -- ก็จะเจออีเมลของตัวเองแล้วแจ้งว่าซ้ำ
        ----------------------------------------------------------------
        IF EXISTS (SELECT 1 FROM dbo.users WHERE email = @PI_EMAIL AND id <> @PI_TARGET_ID)
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_RESULT_CODE  = 'CONFLICT';
            SET @PO_STATUS_MSG   = N'อีเมลนี้ถูกใช้งานแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Update: email already used by another account -> ', @PI_EMAIL);
            RETURN;
        END

        UPDATE dbo.users
        SET    name  = @PI_NAME,
               email = @PI_EMAIL,
               phone = NULLIF(@PI_PHONE, ''),
               role  = @PI_ROLE
        WHERE  id = @PI_TARGET_ID;
    END TRY
    BEGIN CATCH
        SET @PO_STATUS      = 0;
        SET @PO_RESULT_CODE = 'ERROR';

        -- 2627/2601 = ชน UNIQUE ของ email เผื่อมีคนแก้อีเมลเดียวกันพร้อมกันจนหลุดด่าน 5 ไป
        IF ERROR_NUMBER() IN (2601, 2627)
        BEGIN
            SET @PO_RESULT_CODE = 'CONFLICT';
            SET @PO_STATUS_MSG  = N'อีเมลนี้ถูกใช้งานแล้ว';
        END
        ELSE
            SET @PO_STATUS_MSG  = N'ไม่สามารถแก้ไขบัญชีได้';

        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
