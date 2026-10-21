using System.Text.Json.Nodes;
using Microsoft.OpenApi;
using PatientService.Api.Controllers;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace PatientService.Api.Swagger;

public sealed class PatientSearchExampleFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.MethodInfo.DeclaringType != typeof(PatientsController) ||
            context.MethodInfo.Name != nameof(PatientsController.ListAsync))
            return;

        if (operation.RequestBody?.Content?.TryGetValue("application/json", out var body) == true &&
            body is not null)
            body.Example = JsonNode.Parse("""
                {
                  "pageNumber": 1,
                  "pageSize": 20,
                  "match": "and",
                  "filters": [
                    { "col": "firstName", "type": "contains", "value": "Sara" },
                    { "col": "birthDate", "type": "greaterThanOrEqual", "value": "1990-01-01" }
                  ]
                }
                """);
    }
}
