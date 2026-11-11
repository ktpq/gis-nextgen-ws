DECLARE @RC int
DECLARE @PI_ProvinceId int = 1
DECLARE @PI_CategoryId int = 2
DECLARE @PI_Title nvarchar(100) = N'น้ำท่วมถนนลาดพร้าว'
DECLARE @PI_Description nvarchar(max) = N'มีน้ำท่วมขังบริเวณถนน'
DECLARE @PI_Latitude decimal(10,7) = 13.8160000
DECLARE @PI_Longitude decimal(10,7) = 13.8160000
DECLARE @PI_WaterLevelCentimeters decimal(10,2) = 35.00

-- TODO: Set parameter values here.

EXECUTE @RC = [dbo].[WATERREPORT_I] 
   @PI_ProvinceId
  ,@PI_CategoryId
  ,@PI_Title
  ,@PI_Description
  ,@PI_Latitude
  ,@PI_Longitude
  ,@PI_WaterLevelCentimeters
GO
