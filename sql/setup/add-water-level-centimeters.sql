-- Run on an existing database before updating the stored procedures.
-- Rows with missing water levels must be given real measurements first.
IF COL_LENGTH('dbo.WaterReports', 'WaterLevelCentimeters') IS NULL
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.WaterReports)
        THROW 50008, 'Set water levels for existing reports before adding a required column.', 1;

    ALTER TABLE dbo.WaterReports
    ADD WaterLevelCentimeters DECIMAL(10,2) NOT NULL;
END;
GO

IF EXISTS (
    SELECT 1 FROM sys.columns
    WHERE object_id = OBJECT_ID('dbo.WaterReports')
      AND name = 'WaterLevelCentimeters'
      AND is_nullable = 1
)
BEGIN
    IF EXISTS (SELECT 1 FROM dbo.WaterReports WHERE WaterLevelCentimeters IS NULL)
        THROW 50008, 'Set water levels for existing reports before making the column required.', 1;

    ALTER TABLE dbo.WaterReports
    ALTER COLUMN WaterLevelCentimeters DECIMAL(10,2) NOT NULL;
END;
GO
