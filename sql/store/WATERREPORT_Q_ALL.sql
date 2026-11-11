
CREATE OR ALTER PROCEDURE dbo.WATERREPORT_Q_ALL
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
    ORDER BY wr.UpdatedAt DESC, wr.CreatedAt DESC, wr.ReportId DESC;
END;
GO
