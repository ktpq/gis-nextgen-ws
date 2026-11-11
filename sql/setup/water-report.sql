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
    NULL,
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
    NULL,
    'Resolved'
);
GO
