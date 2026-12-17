namespace Api.Shared.Auth;

/// <summary>
/// Extension point implemented by feature modules (e.g. Cart, Favorites) to migrate
/// guest-owned records into an authenticated user account upon login or registration.
/// </summary>
public interface IGuestSessionMergeHandler
{
    /// <summary>
    /// Feature identifier returned in merge summaries (e.g. "cart", "favorites").
    /// </summary>
    string FeatureKey { get; }

    /// <summary>
    /// Transfers or merges records owned by <paramref name="guestSessionId"/> into <paramref name="userId"/>.
    /// Returns the number of merged items.
    /// </summary>
    Task<int> MergeAsync(
        Guid guestSessionId,
        Guid userId,
        CancellationToken cancellationToken = default);
}
