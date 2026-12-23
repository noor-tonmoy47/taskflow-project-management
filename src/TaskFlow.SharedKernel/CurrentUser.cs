using System.Security.Claims;

namespace TaskFlow.SharedKernel;

public static class CurrentUser
{
    /// <summary>The signed-in user's ID, or null when nobody is signed in.</summary>
    public static Guid? FindUserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    /// <summary>The signed-in user's ID. Use only on endpoints that require sign-in.</summary>
    public static Guid UserId(this ClaimsPrincipal principal) =>
        principal.FindUserId() ?? throw new InvalidOperationException("This endpoint must require sign-in.");
}
