
-- =============================================
-- Table 1: Provinces
-- =============================================
CREATE TABLE dbo.Provinces (
    ProvinceId INT IDENTITY(1,1) PRIMARY KEY,
    ProvinceCode VARCHAR(10) NOT NULL UNIQUE,
    ProvinceName NVARCHAR(100) NOT NULL,
    Region NVARCHAR(100) NULL,
    AreaKm2 DECIMAL(12,3) NULL,

    CONSTRAINT CK_Provinces_Area
        CHECK (AreaKm2 > 0)
);
GO

-- =============================================
-- Table 2: ReportCategories
-- =============================================
CREATE TABLE dbo.ReportCategories (
    CategoryId INT IDENTITY(1,1) PRIMARY KEY,
    CategoryName NVARCHAR(100) NOT NULL UNIQUE,
    Description NVARCHAR(255) NULL
);
GO

-- =============================================
-- Table 3: WaterReports
-- =============================================
CREATE TABLE dbo.WaterReports (
    ReportId INT IDENTITY(1,1) PRIMARY KEY,

    ProvinceId INT NOT NULL,
    CategoryId INT NOT NULL,

    Title NVARCHAR(100) NOT NULL,
    Description NVARCHAR(MAX) NULL,

    Latitude DECIMAL(10,7) NOT NULL,
    Longitude DECIMAL(10,7) NOT NULL,
    WaterLevelCentimeters DECIMAL(10,2) NULL, -- NULL when no measurement is available

    Status VARCHAR(20) NOT NULL
        CONSTRAINT DF_WaterReports_Status
        DEFAULT 'Pending',

    CreatedAt DATETIME2(7) NOT NULL
        CONSTRAINT DF_WaterReports_CreatedAt
        DEFAULT SYSUTCDATETIME(),

    UpdatedAt DATETIME2(7) NULL,

    CONSTRAINT FK_WaterReports_Provinces
        FOREIGN KEY (ProvinceId)
        REFERENCES dbo.Provinces(ProvinceId),

    CONSTRAINT FK_WaterReports_Categories
        FOREIGN KEY (CategoryId)
        REFERENCES dbo.ReportCategories(CategoryId),

    CONSTRAINT CK_WaterReports_Latitude
        CHECK (Latitude BETWEEN -90 AND 90),

    CONSTRAINT CK_WaterReports_Longitude
        CHECK (Longitude BETWEEN -180 AND 180),

    CONSTRAINT CK_WaterReports_Status
        CHECK (Status IN (
            'Pending',
            'InProgress',
            'Resolved'
        )),

    CONSTRAINT CK_WaterReports_Title
        CHECK (LEN(TRIM(Title)) > 0)
);
GO

-- Foreign Key Indexes
CREATE INDEX IX_WaterReports_ProvinceId
ON dbo.WaterReports(ProvinceId);
GO

CREATE INDEX IX_WaterReports_CategoryId
ON dbo.WaterReports(CategoryId);
GO
