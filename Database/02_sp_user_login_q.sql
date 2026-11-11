SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- USER_LOGIN_Q : ดึงข้อมูล user ตามอีเมล เพื่อให้ฝั่ง C# เอา password_hash ไปเทียบกับรหัสที่กรอกมา
--
-- ทำไม SP ถึงไม่เช็ครหัสผ่านให้เลย?
--   BCrypt hash มี salt สุ่มฝังอยู่ข้างใน รหัสเดียวกัน hash สองครั้งได้ค่าคนละตัว
--   WHERE password_hash = @PI_PASSWORD จึงไม่มีวันเจอ ต้องให้ BCrypt.Verify() ฝั่ง C# เป็นคนตรวจ
--
-- กรณีไม่พบอีเมล: ส่ง result set ว่างกลับและคง PO_STATUS = 1 ไว้ (ถือว่าทำงานสำเร็จ แค่ไม่มีข้อมูล)
--   สงวน PO_STATUS = 0 ไว้ให้ error จริง ๆ เท่านั้น เพราะฝั่ง Repository จะ throw เมื่อเจอ 0
--   ซึ่งจะกลายเป็น HTTP 500 ทั้งที่เคสนี้ควรตอบ 401
CREATE OR ALTER PROC [dbo].[USER_LOGIN_Q]
    @PI_EMAIL          varchar(100) = NULL,

    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        IF LEN(LTRIM(RTRIM(ISNULL(@PI_EMAIL, '')))) = 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'กรุณาระบุอีเมล';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_EMAIL is required';
            RETURN;
        END

        SELECT
            id            AS Id,
            name          AS Name,
            email         AS Email,
            password_hash AS PasswordHash,
            phone         AS Phone,
            role          AS Role,
            ISNULL(is_active, 1) AS IsActive
        FROM dbo.users
        WHERE email = LTRIM(RTRIM(@PI_EMAIL));
    END TRY
    BEGIN CATCH
        SET @PO_STATUS       = 0;
        SET @PO_STATUS_MSG   = N'ไม่สามารถเข้าสู่ระบบได้';
        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
