CREATE OR ALTER PROCEDURE dbo.WATERREPORT_I
    @PI_ProvinceId INT,
    @PI_CategoryId INT,
    @PI_Title NVARCHAR(100),
    @PI_Description NVARCHAR(MAX) = NULL,
    @PI_Latitude DECIMAL(10,7),
    @PI_Longitude DECIMAL(10,7)
AS
BEGIN

    INSERT INTO WaterReports (
        ProvinceId,
        CategoryId,
        Title,
        Description,
        Latitude,
        Longitude
    )
    VALUES (
        @PI_ProvinceId,
        @PI_CategoryId,
        @PI_Title,
        @PI_Description,
        @PI_Latitude,
        @PI_Longitude
    );

END;