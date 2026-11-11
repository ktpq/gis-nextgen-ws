
-- Provinces
INSERT INTO dbo.Provinces
    (ProvinceCode, ProvinceName, Region, AreaKm2)
VALUES
    ('10', N'กรุงเทพมหานคร', N'ภาคกลาง', 1568.737),
    ('20', N'ชลบุรี', N'ภาคตะวันออก', 4363.000),
    ('50', N'เชียงใหม่', N'ภาคเหนือ', 20107.057);
GO

-- Report Categories
INSERT INTO dbo.ReportCategories
    (CategoryName, Description)
VALUES
    (N'Water Leak', N'ปัญหาท่อน้ำรั่ว'),
    (N'Flood', N'ปัญหาน้ำท่วม'),
    (N'Water Pollution', N'ปัญหาน้ำเสีย');
GO

-- Water Reports
-- Use lookup values rather than assuming identity IDs.
INSERT INTO dbo.WaterReports
    (ProvinceId, CategoryId, Title, Description,
     Latitude, Longitude, WaterLevelCentimeters, Status)
VALUES
(
    (SELECT ProvinceId FROM dbo.Provinces
     WHERE ProvinceCode = '10'),
    (SELECT CategoryId FROM dbo.ReportCategories
     WHERE CategoryName = N'Flood'),
    N'น้ำท่วมถนนลาดพร้าว',
    N'พบปัญหาน้ำท่วมขังบริเวณถนน',
    13.8160000,
    100.6080000,
    35.00,
    'Pending'
),
(
    (SELECT ProvinceId FROM dbo.Provinces
     WHERE ProvinceCode = '20'),
    (SELECT CategoryId FROM dbo.ReportCategories
     WHERE CategoryName = N'Water Pollution'),
    N'น้ำเสียในคลอง',
    N'น้ำมีสีและกลิ่นผิดปกติ',
    13.3611000,
    100.9847000,
    10.00,
    'InProgress'
),
(
    (SELECT ProvinceId FROM dbo.Provinces
     WHERE ProvinceCode = '50'),
    (SELECT CategoryId FROM dbo.ReportCategories
     WHERE CategoryName = N'Water Leak'),
    N'ท่อน้ำประปารั่ว',
    N'พบการรั่วไหลของท่อประปา',
    18.7883000,
    98.9853000,
    20.00,
    'Resolved'
);
GO
