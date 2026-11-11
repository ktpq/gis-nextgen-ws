CREATE OR ALTER PROCEDURE dbo.WATERREPORT_I
    @PI_ProvinceId INT,
    @PI_CategoryId INT,
    @PI_Title NVARCHAR(100),
    @PI_Description NVARCHAR(MAX) = NULL,
    @PI_Latitude DECIMAL(10,7),
    @PI_Longitude DECIMAL(10,7),
    @PI_WaterLevelCentimeters DECIMAL(10,2)
AS
BEGIN
    SET NOCOUNT ON;

    -- Validate Input
    IF NULLIF(TRIM(@PI_Title), N'') IS NULL
        THROW 50001, 'Title is required.', 1;

    IF @PI_Latitude IS NULL OR @PI_Latitude NOT BETWEEN -90 AND 90
        THROW 50002, 'Invalid latitude.', 1;

    IF @PI_Longitude IS NULL OR @PI_Longitude NOT BETWEEN -180 AND 180
        THROW 50003, 'Invalid longitude.', 1;

    IF @PI_WaterLevelCentimeters IS NULL
        THROW 50008, 'Water level is required.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.Provinces
        WHERE ProvinceId = @PI_ProvinceId
    )
        THROW 50004, 'Province not found.', 1;

    IF NOT EXISTS (
        SELECT 1 FROM dbo.ReportCategories
        WHERE CategoryId = @PI_CategoryId
    )
        THROW 50005, 'Category not found.', 1;

    -- Insert Report
    INSERT INTO dbo.WaterReports (
        ProvinceId,
        CategoryId,
        Title,
        Description,
        Latitude,
        Longitude,
        WaterLevelCentimeters
    )
    VALUES (
        @PI_ProvinceId,
        @PI_CategoryId,
        @PI_Title,
        @PI_Description,
        @PI_Latitude,
        @PI_Longitude,
        @PI_WaterLevelCentimeters
    );

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS ReportId;
END;
GO
