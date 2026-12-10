using System.Security.Claims;
using Api.Enums;
using Api.Services;

namespace Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    // Reads the user's Id and role from the JWT; null if the token has no Id
    public static CurrentUser? GetCurrentUser(this ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return string.IsNullOrEmpty(userId)
            ? null
            : new CurrentUser(userId, user.IsInRole(nameof(UserRole.Admin)));
    }
}