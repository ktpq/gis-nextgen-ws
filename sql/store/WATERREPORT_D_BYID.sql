CREATE OR ALTER PROCEDURE dbo.WATERREPORT_D_BYID
    @PI_ReportId INT
AS
BEGIN
    SET NOCOUNT ON;

    DELETE FROM dbo.WaterReports
    WHERE ReportId = @PI_ReportId;

    IF @@ROWCOUNT = 0
        THROW 50007, 'Report not found.', 1;
END;
GO
