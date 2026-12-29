using System.Security.Claims;
using Ridgeline.Domain.Common;

namespace Ridgeline.Api.Auth;

public static class ClaimsPrincipalExtensions
{
    public static UserId GetUserId(this ClaimsPrincipal principal) =>
        new(principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new InvalidOperationException("The endpoint requires a signed-in user."));
}
