using Api.Shared.Domain;

namespace Api.Features.Auth.Entities;

/// <summary>
/// Application user identity supporting email/password and external OAuth providers.
/// </summary>
public sealed class User : AuditableEntity
{
    public string? Email { get; set; }

    public string? NormalizedEmail { get; set; }

    public string? PasswordHash { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? PhoneNumber { get; set; }

    public bool EmailVerified { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? LastLoginAtUtc { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; } = [];

    public ICollection<ExternalLogin> ExternalLogins { get; } = [];
}