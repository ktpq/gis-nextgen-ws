using Microsoft.OpenApi.Models;
using WaterReport.Api.Repositories;
using WaterReport.Api.Repositories.Interfaces;
using WaterReport.Api.Services;
using WaterReport.Api.Services.Interfaces;
using WaterReport.Api.Swagger;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<IWaterReportRepository, WaterReportRepository>();
builder.Services.AddScoped<IWaterReportService, WaterReportService>();
builder.Services.AddScoped<IProvinceRepository, ProvinceRepository>();
builder.Services.AddScoped<IProvinceService, ProvinceService>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ICategoryService, CategoryService>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "WaterReport API",
        Version = "v1",
        Description = "API สำหรับระบบรายงานข้อมูลน้ำ"
    });
    options.OperationFilter<WaterReportCreateRequestExampleFilter>();
    options.OperationFilter<WaterReportUpdateRequestExampleFilter>();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI(options =>
{
    options.SwaggerEndpoint("/swagger/v1/swagger.json", "WaterReport API v1");
});

app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();

app.UseStaticFiles();
app.UseCors("AllowAll");
app.UseAuthorization();
app.MapControllers();

app.Run();

