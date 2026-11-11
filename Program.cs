using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using RoadReport.Api.Repositories;
using RoadReport.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. เปิดใช้งาน Controllers
builder.Services.AddControllers();

// 2. ตั้งค่า Swagger UI ให้พร้อมใช้งานทันที
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "RoadReport API",
        Version = "v1",
        Description = "API ระบบแจ้งซ่อมถนน (GIS)"
    });

    // ทำให้มีปุ่ม Authorize ใน Swagger UI กดใส่ token แล้วยิง endpoint ที่ติด [Authorize] ได้เลย
    // ไม่ต้องเปิด Postman แยก
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "วาง access token ที่ได้จาก /api/auth/login ลงไปตรง ๆ ได้เลย (ไม่ต้องพิมพ์คำว่า Bearer นำหน้า)"
    });

    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });
});

// 3. ตั้งค่า CORS
//    ต้องระบุ origin ทีละตัวชัด ๆ จะใช้ AllowAnyOrigin() ไม่ได้อีกแล้ว
//    เพราะห้ามใช้คู่กับ AllowCredentials() ตามมาตรฐาน CORS
//    (ถ้าใส่คู่กัน ASP.NET Core จะ throw ตอน runtime)
//    และ AllowCredentials() คือสิ่งที่ทำให้เบราว์เซอร์ยอมแนบ cookie ข้าม origin มาให้
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? new[] { "http://localhost:5173" };

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowFrontend", policy =>
    {
        policy.WithOrigins(allowedOrigins)
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

// 4. ตั้งค่า Authentication แบบ JWT Bearer
//    ตัวนี้ทำหน้าที่ "ตรวจ" token ขาเข้า ส่วนการ "ออก" token อยู่ที่ JwtTokenService
var jwtKey = builder.Configuration["Jwt:Key"] ?? string.Empty;

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),

            // ค่า default คือ 5 นาที แปลว่า token ที่หมดอายุแล้วยังใช้ได้อีก 5 นาที
            // ตั้งเป็น 0 เพื่อให้หมดอายุตรงเวลาจริง
            ClockSkew = TimeSpan.Zero
        };

        // โดย default ตัว handler จะอ่าน token จาก header Authorization: Bearer ... อย่างเดียว
        // ต้องสั่งให้มันไปหยิบจาก cookie เอง
        options.Events = new JwtBearerEvents
        {
            OnMessageReceived = context =>
            {
                var cookieName = builder.Configuration["Jwt:CookieName"] ?? "access_token";
                var cookieToken = context.Request.Cookies[cookieName];

                // ใส่ค่าเฉพาะตอนมี cookie จริง ถ้าไม่มีก็ปล่อยให้ handler ไปอ่าน header ตามเดิม
                // เลยรองรับได้สองทาง: เว็บใช้ cookie ส่วน Postman/มือถือ/ปุ่ม Authorize ใน Swagger ใช้ header ได้เหมือนเดิม
                if (!string.IsNullOrEmpty(cookieToken))
                {
                    context.Token = cookieToken;
                }

                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization();

// =========================================================================
// ลงทะเบียน Dependency Injection
// =========================================================================
// รูปแบบ AddXxx<Interface, Implementation> = บอก DI ว่าเมื่อมีคนขอ Interface ให้สร้าง Implementation นี้ให้
// อายุของ object (lifetime) มี 3 แบบ:
//   AddTransient = สร้างใหม่ทุกครั้งที่ถูกขอ (เหมาะกับ class เบา ๆ ไม่เก็บ state)
//   AddScoped    = สร้างใหม่ 1 ตัวต่อ 1 HTTP request
//   AddSingleton = สร้างครั้งเดียวใช้ร่วมกันทั้งแอป (ต้อง thread-safe)
// ใช้ Transient เพราะ class ไม่เก็บ state และ connection ถูกสร้าง/ปิดในแต่ละเมธอดอยู่แล้ว
// Controller ขอ IAuthService -> DI สร้าง AuthService แล้วฉีด IAuthRepository กับ IJwtTokenService ให้เองต่อเป็นทอด ๆ
builder.Services.AddTransient<IAuthService, AuthService>();
builder.Services.AddTransient<IAuthRepository, AuthRepository>();
builder.Services.AddTransient<IJwtTokenService, JwtTokenService>();
builder.Services.AddTransient<IStorageService, MinioStorageService>();
builder.Services.AddTransient<IRequestService, RequestService>();
builder.Services.AddTransient<IRequestRepository, RequestRepository>();
builder.Services.AddTransient<IUserService, UserService>();
builder.Services.AddTransient<IUserRepository, UserRepository>();

var app = builder.Build();

// สร้าง bucket ใน MinIO ถ้ายังไม่มี + ตั้ง policy ให้อ่านรูปได้แบบสาธารณะ
// ทำตอน startup เพื่อให้ clone โปรเจกต์มาแล้วรันได้เลย ไม่ต้องไปกดสร้าง bucket เองใน console
// ถ้า MinIO ยังไม่ขึ้น แอปจะไม่ล้ม แค่ log ไว้ แล้วไปพังตอนอัปรูปจริงพร้อมข้อความที่ชัดกว่า
using (var scope = app.Services.CreateScope())
{
    var storage = scope.ServiceProvider.GetRequiredService<IStorageService>();
    var startupLogger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();

    try
    {
        await storage.EnsureBucketAsync();
    }
    catch (Exception ex)
    {
        startupLogger.LogError(ex, "เตรียม bucket ใน MinIO ไม่สำเร็จ ตรวจว่า service ที่ {Endpoint} ทำงานอยู่หรือไม่",
            builder.Configuration["Minio:Endpoint"]);
    }
}

// 5. เปิดหน้า Swagger UI เสมอ
app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "RoadReport API v1");
});

// 6. ถ้าเข้าหน้าเว็บหลัก "/" ให้วิ่งไปเปิดหน้า "/swagger" อัตโนมัติ
app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.UseStaticFiles();
app.UseCors("AllowFrontend");

// ลำดับสำคัญมาก: UseAuthentication ต้องมาก่อน UseAuthorization เสมอ
// Authentication = "คุณคือใคร" (ถอด token ออกมาเป็น claim)
// Authorization  = "คุณมีสิทธิ์ทำสิ่งนี้ไหม" (เอา claim ไปเทียบกับ [Authorize])
// ถ้าสลับลำดับหรือลืม UseAuthentication ทุก endpoint ที่ติด [Authorize] จะตอบ 401 ตลอด
// แม้จะส่ง token ที่ถูกต้องมาก็ตาม
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
