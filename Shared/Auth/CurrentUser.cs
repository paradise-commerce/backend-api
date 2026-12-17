using System.Security.Claims;
using Api.Shared.Domain;

namespace Api.Shared.Auth;

/// <summary>
/// Resolves the authenticated user from the active HTTP context claims.
/// </summary>
internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public Guid? UserId
    {
        get
        {
            var principal = httpContextAccessor.HttpContext?.User;

            var rawId = principal?.Identity?.IsAuthenticated == true
                ? principal.FindFirstValue(ClaimTypes.NameIdentifier)
                  ?? principal.FindFirstValue("sub")
                : null;

            return Guid.TryParse(rawId, out var userId) ? userId : null;
        }
    }

    public string? Email =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.Email)
        ?? httpContextAccessor.HttpContext?.User.FindFirstValue("email");

    public bool IsAuthenticated => UserId.HasValue;

    public Guid GetRequiredUserId() =>
        UserId ?? throw new UnauthorizedException(
            "Authentication is required.",
            "authentication_required");
}
