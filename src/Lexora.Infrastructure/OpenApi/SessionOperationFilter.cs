using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Lexora.Infrastructure.OpenApi;

public class SessionOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (context.ApiDescription.HttpMethod is "POST" or "PUT" &&
            !context.ApiDescription.ActionDescriptor.FilterDescriptors.Any(filter => filter.Filter is IgnoreAntiforgeryTokenAttribute))
        {
            operation.Parameters ??= [];
            operation.Parameters.Add(new OpenApiParameter
            {
                Name = "X-CSRF-Token", In = ParameterLocation.Header, Required = true,
                Description = "Fetch /api/auth/csrf in the same browser session immediately before this request.",
                Schema = new OpenApiSchema { Type = JsonSchemaType.String }
            });
        }
        if (!context.ApiDescription.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security = [new OpenApiSecurityRequirement
                { [new OpenApiSecuritySchemeReference("AdminSession", context.Document)] = [] }];
        }
    }
}
