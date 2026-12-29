using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;
using Ridgeline.Application.Ports;
using Ridgeline.Domain.Common;
using Ridgeline.Domain.Users;

namespace Ridgeline.Api.Auth;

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
