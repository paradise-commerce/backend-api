using Api.Features.Auth.Dtos;

namespace Api.Features.Auth.Services;

public interface IAuthService
{
    Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AuthResponse> LoginAsync(
        LoginRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AuthResponse> RefreshAsync(
        RefreshTokenRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task LogoutAsync(
        LogoutRequest request,
        Guid? currentUserId,
        CancellationToken cancellationToken = default);

    Task LogoutAllAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<AuthUserResponse> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);
}
