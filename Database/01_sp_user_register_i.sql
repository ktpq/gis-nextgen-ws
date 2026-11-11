SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- USER_REGISTER_I : สมัครสมาชิกใหม่
-- หมายเหตุ: SP ไม่ได้ hash รหัสผ่านเอง ฝั่ง C# hash ด้วย BCrypt มาแล้วส่ง @PI_PASSWORD_HASH เข้ามา
CREATE OR ALTER PROC [dbo].[USER_REGISTER_I]
    @PI_NAME           nvarchar(100),
    @PI_EMAIL          varchar(100),
    @PI_PASSWORD_HASH  varchar(255),
    @PI_PHONE          varchar(20) = NULL,
    @PI_ROLE           varchar(20) = 'User',

    @PO_USER_ID        int           OUTPUT,
    @PO_STATUS         int           OUTPUT,
    @PO_STATUS_MSG     nvarchar(max) OUTPUT,
    @PO_ERROR_DETAIL   nvarchar(max) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    SET @PO_STATUS       = 1;
    SET @PO_USER_ID      = 0;
    SET @PO_STATUS_MSG   = NULL;
    SET @PO_ERROR_DETAIL = NULL;

    BEGIN TRY
        IF LEN(LTRIM(RTRIM(ISNULL(@PI_NAME, '')))) = 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'กรุณาระบุชื่อ';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_NAME is required';
            RETURN;
        END

        IF LEN(LTRIM(RTRIM(ISNULL(@PI_EMAIL, '')))) = 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'กรุณาระบุอีเมล';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_EMAIL is required';
            RETURN;
        END

        IF LEN(LTRIM(RTRIM(ISNULL(@PI_PASSWORD_HASH, '')))) = 0
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'ไม่สามารถสมัครสมาชิกได้';
            SET @PO_ERROR_DETAIL = N'Validation: @PI_PASSWORD_HASH is required';
            RETURN;
        END

        IF @PI_ROLE NOT IN ('User', 'Admin', 'Technician')
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'สิทธิ์ผู้ใช้ไม่ถูกต้อง';
            SET @PO_ERROR_DETAIL = CONCAT(N'Validation: @PI_ROLE must be User/Admin/Technician but got ', @PI_ROLE);
            RETURN;
        END

        IF EXISTS (SELECT 1 FROM dbo.users WHERE email = @PI_EMAIL)
        BEGIN
            SET @PO_STATUS       = 0;
            SET @PO_STATUS_MSG   = N'อีเมลนี้ถูกใช้งานแล้ว';
            SET @PO_ERROR_DETAIL = CONCAT(N'Duplicate: email already exists -> ', @PI_EMAIL);
            RETURN;
        END

        INSERT INTO dbo.users (name, email, password_hash, phone, role, is_active)
        VALUES (
            LTRIM(RTRIM(@PI_NAME)),
            LTRIM(RTRIM(@PI_EMAIL)),
            @PI_PASSWORD_HASH,
            NULLIF(LTRIM(RTRIM(ISNULL(@PI_PHONE, ''))), ''),
            @PI_ROLE,
            1
        );

        SET @PO_USER_ID = CAST(SCOPE_IDENTITY() AS int);

        SELECT
            id    AS UserId,
            name  AS Name,
            email AS Email,
            role  AS Role
        FROM dbo.users
        WHERE id = @PO_USER_ID;
    END TRY
    BEGIN CATCH
        SET @PO_STATUS = 0;

        -- 2627/2601 = ชน UNIQUE constraint ของคอลัมน์ email
        -- เกิดได้ถ้าสองคนสมัคร email เดียวกันพร้อมกันจนหลุดด่าน IF EXISTS ข้างบนไป
        IF ERROR_NUMBER() IN (2601, 2627)
            SET @PO_STATUS_MSG = N'อีเมลนี้ถูกใช้งานแล้ว';
        ELSE
            SET @PO_STATUS_MSG = N'ไม่สามารถสมัครสมาชิกได้';

        SET @PO_ERROR_DETAIL = CONCAT('Error ', ERROR_NUMBER(), ' at line ', ERROR_LINE(), ': ', ERROR_MESSAGE());
    END CATCH
END
GO
