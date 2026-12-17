namespace Api.Shared.Auth;

/// <summary>
/// Resolves an opaque guest session token to an active GuestSession ID.
/// </summary>
public interface IGuestSessionResolver
{
    Task<Guid?> ResolveActiveGuestSessionIdAsync(
        string? guestToken,
        CancellationToken cancellationToken = default);
}
