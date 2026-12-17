namespace Api.Features.Auth.Dtos;

public sealed record GuestSessionResponse(
    Guid GuestSessionId,
    string GuestToken,
    DateTime ExpiresAtUtc);
