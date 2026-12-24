namespace Api.Features.Auth.Services;

public sealed record UserSecurityState(
    bool IsActive,
    string SecurityStamp,
    DateTimeOffset? LockoutEnd,
    IReadOnlyList<string> Roles)
{
    public bool IsEffectivelyActive(DateTimeOffset utcNow) =>
        IsActive && (!LockoutEnd.HasValue || LockoutEnd.Value <= utcNow);
}

/// <summary>
/// Short-TTL cache backing real-time ban and SecurityStamp revocation checks in JwtBearerEvents.
/// </summary>
public interface IUserSecurityStateCache
{
    Task<UserSecurityState?> GetOrLoadAsync(Guid userId, CancellationToken cancellationToken = default);
    void Invalidate(Guid userId);
}
