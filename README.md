# WaterReport API

โปรเจกต์ .NET 8 Web API สำหรับระบบรายงานข้อมูลน้ำ ใช้การเชื่อมต่อ SQL Server จาก `appsettings.json` ผ่าน `ConnectionStrings:DefaultDb`

## เริ่มใช้งาน

ต้องมี .NET 8 SDK และ SQL Server ที่เข้าถึงได้ตาม connection string ที่กำหนดไว้

```bash
dotnet restore WaterReport.sln
dotnet run --project WaterReport.Api.csproj
```

เปิด `http://localhost:5050/swagger` แล้วเรียก `GET /api/Health/ping-db` เพื่อตรวจการเชื่อมต่อฐานข้อมูล หากต้องใช้ค่าการเชื่อมต่อเฉพาะเครื่อง ให้ตั้งค่า `ConnectionStrings__DefaultDb` ผ่าน environment variable หรือ .NET user secrets แทนการแก้ไขและ commit รหัสผ่าน

เรียก `GET /api/water-reports` เพื่อดึงรายงานทั้งหมดผ่าน stored procedure `dbo.WATERREPORT_Q_ALL` ผลลัพธ์มี `provinceId`, `categoryId` และ `waterLevelCentimeters` ฐานข้อมูลต้องติดตั้ง procedure จาก `sql/store/WATERREPORT_Q_ALL.sql` ก่อน

เรียก `POST /api/water-reports` เพื่อเพิ่มรายงานใหม่ผ่าน `dbo.WATERREPORT_I` โดยส่ง JSON เช่น:

```json
{
  "provinceId": 1,
  "categoryId": 2,
  "title": "น้ำท่วมถนน",
  "description": "มีน้ำท่วมขัง",
  "latitude": 13.7563,
  "longitude": 100.5018,
  "waterLevelCentimeters": 35.00
}
```

เมื่อสำเร็จ API ตอบ HTTP 201 พร้อม `{"reportId": 123}` (`123` เป็นเพียงตัวอย่าง) ต้องส่ง `waterLevelCentimeters` โดยมีทศนิยมไม่เกินสองตำแหน่งและห้ามเป็น `null` ให้ติดตั้งหรืออัปเดต procedure ด้วย `sql/store/WATERREPORT_I.sql` ก่อนลอง POST เพราะ procedure ต้องคืน `ReportId` ของแถวที่สร้างและตรวจ Title, พิกัด, จังหวัด และหมวดหมู่ หากข้อมูลไม่ถูกต้อง API ตอบ HTTP 400 ส่วน `Status` และ `CreatedAt` ใช้ค่า default ในฐานข้อมูล

เรียก `PUT /api/water-reports/{reportId}` เพื่อแก้รายงานที่มีอยู่ โดยส่ง `provinceId`, `categoryId`, `title`, `description`, `latitude`, `longitude`, `waterLevelCentimeters` และ `status` ใน JSON body ค่า `status` ต้องเป็น `Pending`, `InProgress` หรือ `Resolved` ส่วน `waterLevelCentimeters` ต้องเป็นตัวเลขที่มีทศนิยมไม่เกินสองตำแหน่งและห้ามเป็น `null` เมื่อสำเร็จ API ตอบ HTTP 200 พร้อมข้อมูลแถวที่แก้; ถ้าไม่พบ `reportId` จะตอบ 404 ติดตั้ง procedure จาก `sql/store/WATERREPORT_U.sql` ก่อนลอง PUT

เรียก `DELETE /api/water-reports/{reportId}` เพื่อลบรายงานตาม ID โดยไม่ต้องส่ง body เมื่อสำเร็จ API ตอบ HTTP 204; ถ้าไม่พบ ID จะตอบ 404 ติดตั้ง procedure จาก `sql/store/WATERREPORT_D_BYID.sql` ก่อนลอง DELETE

## โครงสร้าง API

`WaterReportsController` รับ HTTP request และเรียก `IWaterReportService` จากนั้น `WaterReportService` เรียก `IWaterReportRepository` เพื่ออ่านข้อมูลผ่าน Dapper จาก `dbo.WATERREPORT_Q_ALL` ผลลัพธ์ถูก map เป็น `WaterReportQueryModel` ก่อนที่ service จะแปลงเป็น `WaterReportQueryResponseDto` สำหรับส่งกลับเป็น JSON

สำหรับ POST, Controller รับ `WaterReportCreateRequestDto`; Service แปลงเป็น `WaterReportCreateModel`; Repository เรียก `dbo.WATERREPORT_I` และส่ง `ReportId` ที่สร้างกลับผ่าน `WaterReportCreateResponseDto`

สำหรับ PUT, Controller รับ `WaterReportUpdateRequestDto`; Service แปลงเป็น `WaterReportUpdateModel`; Repository เรียก `dbo.WATERREPORT_U` แล้วส่งข้อมูลที่อัปเดตผ่าน `WaterReportUpdateResponseDto`

สำหรับ DELETE, Controller รับ `reportId` จาก URL; Service ส่งต่อให้ Repository เรียก `dbo.WATERREPORT_D_BYID` โดยไม่มี Request DTO หรือ Response DTO

```bash
dotnet build WaterReport.sln
```
