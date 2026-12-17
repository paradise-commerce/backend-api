using Api.Shared.Domain;

namespace Api.Features.Auth.Entities;

/// <summary>
/// Tracks anonymous guest sessions so guest cart/favorites can be merged after sign-in.
/// </summary>
public sealed class GuestSession : AuditableEntity
{
    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public Guid? MergedIntoUserId { get; set; }

    public User? MergedIntoUser { get; set; }

    public DateTime? MergedAtUtc { get; set; }

    public string? DeviceInfo { get; set; }

    public bool IsExpired(DateTime utcNow) => ExpiresAtUtc <= utcNow;

    public bool IsMerged => MergedIntoUserId.HasValue;
}
