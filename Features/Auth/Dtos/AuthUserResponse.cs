namespace Api.Features.Auth.Dtos;

public sealed record AuthUserResponse(
    Guid Id,
    string? Email,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    bool EmailVerified,
    bool HasPassword,
    bool IsActive,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    IReadOnlyList<string> LinkedProviders,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);
