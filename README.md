# WaterReport API

โปรเจกต์ .NET 8 Web API สำหรับระบบรายงานข้อมูลน้ำ ใช้การเชื่อมต่อ SQL Server เดิมจาก `appsettings.json` ผ่าน `ConnectionStrings:DefaultDb` ขณะนี้มี endpoint สำหรับตรวจการเชื่อมต่อฐานข้อมูล และพร้อมเพิ่ม API สำหรับข้อมูลรายงานน้ำ

## เริ่มใช้งาน

ต้องมี .NET 8 SDK และ SQL Server ที่เข้าถึงได้ตาม connection string ที่กำหนดไว้

```bash
dotnet restore WaterReport.sln
dotnet run --project WaterReport.Api.csproj
```

เปิด `http://localhost:5050/swagger` แล้วเรียก `GET /api/Health/ping-db` เพื่อตรวจการเชื่อมต่อฐานข้อมูล หากต้องใช้ค่าการเชื่อมต่อเฉพาะเครื่อง ให้ตั้งค่า `ConnectionStrings__DefaultDb` ผ่าน environment variable หรือ .NET user secrets แทนการแก้ไขและ commit รหัสผ่าน

```bash
dotnet build WaterReport.sln
```
