using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
namespace ApiAggregator.Api.Auth;

/// <summary>Adds the Bearer scheme to the OpenAPI document, so the docs UI
//can send a token.</summary>
internal sealed class BearerSecuritySchemeTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(OpenApiDocument document,
    OpenApiDocumentTransformerContext context, CancellationToken
    cancellationToken)
    {
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string,

        IOpenApiSecurityScheme>();

        document.Components.SecuritySchemes["Bearer"] = new

        OpenApiSecurityScheme

        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT",
            Description = "Paste the accessToken returned by POST /api/auth/token."
        };
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference("Bearer", document)] = []
        });
        return Task.CompletedTask;
    }
}