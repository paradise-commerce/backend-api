using Api.Features.Auth.Entities;

namespace Api.Features.Auth.Services;

public sealed record IssuedAccessToken(string Token, DateTime ExpiresAtUtc);

public interface ITokenService
{
    IssuedAccessToken CreateAccessToken(User user, string authProvider, IReadOnlyList<string> roles);
    string GenerateOpaqueToken();
    string HashToken(string rawToken);
}
