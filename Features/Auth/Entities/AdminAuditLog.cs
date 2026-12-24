using Api.Shared.Domain;

namespace Api.Features.Auth.Entities;

/// <summary>
/// Append-only record of high-privilege security and RBAC actions (bans, unbans, role/permission changes).
/// </summary>
public sealed class AdminAuditLog : BaseEntity
{
    public Guid? ActorUserId { get; set; }

    public Guid? TargetUserId { get; set; }

    public string Action { get; set; } = string.Empty;

    public string? Reason { get; set; }

    public string? MetadataJson { get; set; }

    public string? IpAddress { get; set; }

    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
}
