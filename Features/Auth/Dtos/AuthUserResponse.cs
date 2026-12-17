namespace Api.Features.Auth.Dtos;

public sealed record AuthUserResponse(
    Guid Id,
    string? Email,
    string? FirstName,
    string? LastName,
    string? PhoneNumber,
    bool EmailVerified,
    bool HasPassword,
    IReadOnlyList<string> LinkedProviders,
    DateTime CreatedAtUtc,
    DateTime? LastLoginAtUtc);
