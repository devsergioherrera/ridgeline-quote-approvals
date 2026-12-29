using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Api;

/// <summary>
/// Demo sign-in: trusts the user id in a header. Production must replace it with single sign-on,
/// because anyone can type someone else's id.
/// </summary>
public sealed class UserIdAuthenticationHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder, IUserRepository users)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "UserId";
    public const string HeaderName = "X-User-Id";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        string? value = Request.Headers[HeaderName];
        if (string.IsNullOrWhiteSpace(value))
        {
            return AuthenticateResult.NoResult();
        }

        User? user = await users.FindAsync(new UserId(value.Trim()), Context.RequestAborted);
        if (user is null)
        {
            return AuthenticateResult.Fail("Unknown user.");
        }

        ClaimsIdentity identity = new(
            [new Claim(ClaimTypes.NameIdentifier, user.Id.Value), new Claim(ClaimTypes.Name, user.Name)], SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }
}

public static class ClaimsPrincipalExtensions
{
    public static UserId GetUserId(this ClaimsPrincipal principal) =>
        new(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The endpoint requires a signed-in user."));
}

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
