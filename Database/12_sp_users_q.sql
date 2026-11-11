SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- USERS_Q : รายชื่อบัญชีพนักงาน สำหรับหน้าจัดการผู้ใช้ของแอดมิน
--
-- คืนเฉพาะ Admin กับ Technician เท่านั้น ไม่เคยคืนประชาชน (role = 'User')
-- เพราะประชาชนสมัครเองและหน้าจัดการผู้ใช้ไม่ได้ดูแลบัญชีกลุ่มนั้น
-- ผลพลอยได้คือ endpoint นี้ใช้ไล่เก็บอีเมลประชาชนไม่ได้
--
-- ไม่มี pagination เพราะหน้าจอไม่มี และจำนวนพนักงานเทศบาลอยู่ในหลักสิบ
-- (ต่างจาก REQUESTS_Q ที่จำนวนคำร้องโตได้ไม่จำกัด)
CREATE OR ALTER PROC [dbo].[USERS_Q]
    @PI_ROLE             varchar(20)   = NULL,
    @PI_INCLUDE_INACTIVE bit           = 0,

    @PO_STATUS           int           OUTPUT,
    @PO_STATUS_MSG       nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL     nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        SET @PI_ROLE = NULLIF(LTRIM(RTRIM(ISNULL(@PI_ROLE, ''))), '');

        -- หน้านี้ดูแลแค่สองบทบาท ส่ง 'User' มาถือว่าผิด ไม่ใช่ "กรองไม่เจอ"
        IF @PI_ROLE IS NOT NULL AND @PI_ROLE NOT IN ('Admin', 'Technician')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'บทบาทที่เลือกไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_ROLE must be Admin or Technician but got ', @PI_ROLE);
            RETURN;
        END

        SELECT
            u.id                    AS Id,
            u.name                  AS Name,
            u.email                 AS Email,
            u.phone                 AS Phone,
            u.role                  AS Role,
            ISNULL(u.is_active, 1)  AS IsActive,
            u.created_at            AS CreatedAt,

            -- จำนวนงานที่ช่างคนนี้ถืออยู่ตอนนี้
            -- หน้าจอใช้ทั้งแสดงในคอลัมน์ และคุมว่าปิดบัญชีได้หรือยัง
            -- นับมาให้ในแถวเดียวกันเลย จะได้ไม่ต้องให้ frontend ยิงเพิ่มรายคน
            (
                SELECT COUNT(*)
                FROM dbo.requests r
                WHERE r.technician_id = u.id
                  AND r.status = 'InProgress'
            )                       AS ActiveJobs
        FROM dbo.users u
        WHERE u.role <> 'User'
          AND (@PI_ROLE IS NULL OR u.role = @PI_ROLE)
          AND (@PI_INCLUDE_INACTIVE = 1 OR ISNULL(u.is_active, 1) = 1)
        -- หน้าจอไม่มีการเรียงให้ผู้ใช้เลือก เลยเรียงให้อ่านง่ายไว้ก่อน
        ORDER BY u.role, u.name;

        -- ไม่มี password_hash ในรายการคอลัมน์ข้างบนโดยเจตนา
        -- ไม่ใช่แค่ "ไม่ map" แต่ไม่ดึงออกมาจากฐานข้อมูลตั้งแต่แรก
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'ไม่สามารถดึงรายชื่อผู้ใช้ได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
