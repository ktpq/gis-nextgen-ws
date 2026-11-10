using Microsoft.OpenApi.Models;
using NextGenCinema.Api.Repositories;
using NextGenCinema.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. เปิดใช้งาน Controllers
builder.Services.AddControllers();


// 2. ตั้งค่า Swagger UI ให้พร้อมใช้งานทันที
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "NextGen Cinema API (Bootcamp)",
        Version = "v1",
        Description = "API สำหรับฝึกอบรม SQL Server Stored Procedure และ .NET Backend"
    });
});

// 3. ตั้งค่า CORS เพื่อให้หน้าเว็บเรียกใช้ API ได้โดยไม่ติดบล็อก
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

// =========================================================================
// TODO: ในช่วง Workshop ผู้สอนจะพานักศึกษาลงทะเบียน Dependency Injection ที่นี่
// ตัวอย่าง: builder.Services.AddScoped<ICinemaRepository, CinemaRepository>();
// =========================================================================
// รูปแบบ AddXxx<Interface, Implementation> = บอก DI ว่าเมื่อมีคนขอ Interface ให้สร้าง Implementation นี้ให้
// อายุของ object (lifetime) มี 3 แบบ:
//   AddTransient = สร้างใหม่ทุกครั้งที่ถูกขอ (เหมาะกับ class เบา ๆ ไม่เก็บ state)
//   AddScoped    = สร้างใหม่ 1 ตัวต่อ 1 HTTP request (นิยมใช้กับ Service/Repository ที่ต้องแชร์กันใน request เดียว)
//   AddSingleton = สร้างครั้งเดียวใช้ร่วมกันทั้งแอป (ต้อง thread-safe)
// ตัวอย่างนี้ใช้ Transient เพราะ class ไม่เก็บ state และ connection ถูกสร้าง/ปิดในแต่ละเมธอดอยู่แล้ว
// Controller ขอ IBookingService -> DI สร้าง BookingService และฉีด IBookingRepository ให้เองต่อเป็นทอด ๆ
builder.Services.AddTransient<IBookingService, BookingService>();
builder.Services.AddTransient<IBookingRepository, BookingRepository>();


var app = builder.Build();

// 4. เปิดหน้า Swagger UI เสมอ
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "NextGen Cinema API v1");
});

// 5. ถ้าเข้าหน้าเว็บหลัก "/" ให้วิ่งไปเปิดหน้า "/swagger" อัตโนมัติ
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.UseStaticFiles();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();

