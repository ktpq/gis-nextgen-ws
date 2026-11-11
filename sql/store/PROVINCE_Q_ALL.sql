CREATE OR ALTER PROCEDURE dbo.PROVINCE_Q_ALL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        ProvinceId,
        ProvinceCode,
        ProvinceName,
        Region,
        AreaKm2
    FROM dbo.Provinces
    ORDER BY ProvinceId;
END;
GO
