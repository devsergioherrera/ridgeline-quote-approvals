using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Ridgeline.Api.Auth;

namespace Ridgeline.Api.OpenApi;

/// <summary>Shows the user id field in Swagger UI and sends it with every request.</summary>
public sealed class UserIdSecurityTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document, OpenApiDocumentTransformerContext context, CancellationToken cancellationToken)
    {
        document.Info.Title = "Ridgeline Quote Approvals";
        document.Info.Description =
            "Sign in with a user id: S01-S03 specialists, U01-U03 regional managers, U04 director (backup), U05 VP of Sales.";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes[UserIdAuthenticationHandler.SchemeName] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Header,
            Name = UserIdAuthenticationHandler.HeaderName,
            Description = "User id, for example S01 or U04.",
        };
        document.Security ??= [];
        document.Security.Add(new OpenApiSecurityRequirement
        {
            [new OpenApiSecuritySchemeReference(UserIdAuthenticationHandler.SchemeName, document)] = [],
        });
        return Task.CompletedTask;
    }
}
