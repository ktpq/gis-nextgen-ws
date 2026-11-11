DECLARE @RC int
DECLARE @PI_ReportId int = 5
DECLARE @PI_ProvinceId int = 1
DECLARE @PI_CategoryId int = 2
DECLARE @PI_Title nvarchar(100) = N'น้ำท่วมถนนลาดพร้าว'
DECLARE @PI_Description nvarchar(max) = N'เจ้าหน้าที่กำลังดำเนินการ'
DECLARE @PI_Latitude decimal(10,7) = 13.8160000
DECLARE @PI_Longitude decimal(10,7) = 100.6080000
DECLARE @PI_Status varchar(20) = 'InProgress'
DECLARE @PI_WaterLevelCentimeters decimal(10,2) = 50.00

-- TODO: Set parameter values here.

EXECUTE @RC = [dbo].[WATERREPORT_U] 
   @PI_ReportId
  ,@PI_ProvinceId
  ,@PI_CategoryId
  ,@PI_Title
  ,@PI_Description
  ,@PI_Latitude
  ,@PI_Longitude
  ,@PI_Status
  ,@PI_WaterLevelCentimeters
GO
