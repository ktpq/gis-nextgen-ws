CREATE OR ALTER PROCEDURE dbo.WATERREPORT_Q_SEARCH
    @PI_KEYWORD NVARCHAR(100) = NULL,
    @PI_ProvinceId INT = NULL,
    @PI_CategoryId INT = NULL,
    @PI_Status VARCHAR(20) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        wr.ReportId,
        wr.ProvinceId,
        wr.CategoryId,
        wr.Title,
        wr.Description,

        p.ProvinceCode,
        p.ProvinceName,
        p.Region,

        c.CategoryName,

        wr.Latitude,
        wr.Longitude,
        wr.WaterLevelCentimeters,
        wr.Status,
        wr.CreatedAt,
        wr.UpdatedAt
    FROM dbo.WaterReports wr
    JOIN dbo.Provinces p ON wr.ProvinceId = p.ProvinceId
    JOIN dbo.ReportCategories c ON wr.CategoryId = c.CategoryId
    WHERE
        (NULLIF(LTRIM(RTRIM(@PI_KEYWORD)), N'') IS NULL
            OR wr.Title LIKE N'%' + LTRIM(RTRIM(@PI_KEYWORD)) + N'%')
        AND (@PI_ProvinceId IS NULL OR wr.ProvinceId = @PI_ProvinceId)
        AND (@PI_CategoryId IS NULL OR wr.CategoryId = @PI_CategoryId)
        AND (NULLIF(LTRIM(RTRIM(@PI_Status)), '') IS NULL
            OR wr.Status = LTRIM(RTRIM(@PI_Status)))
    ORDER BY wr.UpdatedAt DESC, wr.CreatedAt DESC, wr.ReportId DESC;

END;
GO
