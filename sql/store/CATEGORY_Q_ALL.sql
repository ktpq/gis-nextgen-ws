CREATE OR ALTER PROCEDURE dbo.CATEGORY_Q_ALL
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        CategoryId,
        CategoryName,
        Description
    FROM dbo.ReportCategories
    ORDER BY CategoryId;
END;
GO
