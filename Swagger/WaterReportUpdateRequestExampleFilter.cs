using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using WaterReport.Api.Controllers;

namespace WaterReport.Api.Swagger;

public sealed class WaterReportUpdateRequestExampleFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(WaterReportsController)
            || context.MethodInfo.Name != nameof(WaterReportsController.UpdateWaterReportAsync)
            || operation.RequestBody is null)
        {
            return;
        }

        foreach (var content in operation.RequestBody.Content)
        {
            if (!content.Key.Contains("json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            content.Value.Example = new OpenApiObject
            {
                ["provinceId"] = new OpenApiInteger(1),
                ["categoryId"] = new OpenApiInteger(2),
                ["title"] = new OpenApiString("น้ำท่วมถนน"),
                ["description"] = new OpenApiString("อัปเดตสถานการณ์น้ำท่วม"),
                ["latitude"] = new OpenApiDouble(13.7563),
                ["longitude"] = new OpenApiDouble(100.5018),
                ["waterLevelCentimeters"] = new OpenApiDouble(50.00),
                ["status"] = new OpenApiString("InProgress")
            };
        }
    }
}
