namespace Api.Features.Auth.Dtos;

public sealed record AuthResponse(
    string AccessToken,
    DateTime AccessTokenExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    string TokenType,
    AuthUserResponse User,
    GuestMergeSummaryResponse? GuestMerge = null);
