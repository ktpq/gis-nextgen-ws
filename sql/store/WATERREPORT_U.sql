
CREATE OR ALTER PROCEDURE dbo.WATERREPORT_U
    @PI_ReportId INT,
    @PI_ProvinceId INT,
    @PI_CategoryId INT,
    @PI_Title NVARCHAR(100),
    @PI_Description NVARCHAR(MAX) = NULL,
    @PI_Latitude DECIMAL(10,7),
    @PI_Longitude DECIMAL(10,7),
    @PI_Status VARCHAR(20),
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

    IF @PI_Status IS NULL OR @PI_Status NOT IN ('Pending', 'InProgress', 'Resolved')
        THROW 50006, 'Invalid status.', 1;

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

    -- Update Report
    UPDATE dbo.WaterReports
    SET
        ProvinceId = @PI_ProvinceId,
        CategoryId = @PI_CategoryId,
        Title = @PI_Title,
        Description = @PI_Description,
        Latitude = @PI_Latitude,
        Longitude = @PI_Longitude,
        WaterLevelCentimeters = @PI_WaterLevelCentimeters,
        Status = @PI_Status,
        UpdatedAt = SYSDATETIME()
    WHERE ReportId = @PI_ReportId;

    IF @@ROWCOUNT = 0
        THROW 50007, 'Report not found.', 1;

    -- Return Updated Report
    SELECT *
    FROM dbo.WaterReports
    WHERE ReportId = @PI_ReportId;
END;
GO
