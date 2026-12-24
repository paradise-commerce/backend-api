using Api.Shared.Domain;
using Microsoft.AspNetCore.Identity;

namespace Api.Features.Auth.Entities;

/// <summary>
/// ASP.NET Core Identity application user supporting email/password, OAuth, roles, permissions, and real-time bans.
/// </summary>
public sealed class User : IdentityUser<Guid>, IAuditableEntity
{
    public User()
    {
        Id = Guid.NewGuid();
        SecurityStamp = Guid.NewGuid().ToString("N");
    }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime? BannedAtUtc { get; set; }

    public string? BanReason { get; set; }

    public Guid? BannedByUserId { get; set; }

    public DateTime? LastLoginAtUtc { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? UpdatedAtUtc { get; set; }

    public ICollection<RefreshToken> RefreshTokens { get; } = [];

    public ICollection<ExternalLogin> ExternalLogins { get; } = [];
}