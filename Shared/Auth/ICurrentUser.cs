namespace Api.Shared.Auth;

/// <summary>
/// Provides access to the currently authenticated user's identity claims.
/// </summary>
public interface ICurrentUser
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Roles { get; }

    bool IsInRole(string role);
    Guid GetRequiredUserId();
}
