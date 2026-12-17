using Api.Shared.Domain;

namespace Api.Features.Auth.Entities;

/// <summary>
/// Persisted refresh token hash supporting token rotation and reuse detection.
/// </summary>
public sealed class RefreshToken : AuditableEntity
{
    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public string? DeviceInfo { get; set; }

    public string? CreatedByIp { get; set; }

    public bool IsActive(DateTime utcNow) => RevokedAtUtc is null && ExpiresAtUtc > utcNow;
}
