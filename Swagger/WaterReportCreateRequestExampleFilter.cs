using Microsoft.OpenApi.Any;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using WaterReport.Api.Controllers;

namespace WaterReport.Api.Swagger;

public sealed class WaterReportCreateRequestExampleFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(WaterReportsController)
            || context.MethodInfo.Name != nameof(WaterReportsController.CreateWaterReportAsync)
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
                ["description"] = new OpenApiString("มีน้ำท่วมขัง"),
                ["latitude"] = new OpenApiDouble(13.7563),
                ["longitude"] = new OpenApiDouble(100.5018),
                ["waterLevelCentimeters"] = new OpenApiDouble(35.00)
            };
        }
    }
}
