-- Run once on an existing database before updating the stored procedures.
IF COL_LENGTH('dbo.WaterReports', 'WaterLevelCentimeters') IS NULL
BEGIN
    ALTER TABLE dbo.WaterReports
    ADD WaterLevelCentimeters DECIMAL(10,2) NULL;
END;
GO
