using Api.Shared.Domain;

namespace Api.Features.Auth.Entities;

/// <summary>
/// Links a user account to an external OAuth identity provider (Google, Apple).
/// </summary>
public sealed class ExternalLogin : AuditableEntity
{
    public Guid UserId { get; set; }

    public User User { get; set; } = null!;

    public ExternalAuthProvider Provider { get; set; }

    public string ProviderSubject { get; set; } = string.Empty;

    public string? ProviderEmail { get; set; }
}
