using Api.Features.Auth.Dtos;
using Api.Features.Auth.Entities;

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

    Task<AuthResponse> OAuthLoginAsync(
        ExternalAuthProvider provider,
        OAuthLoginRequest request,
        ClientRequestMetadata metadata,
        CancellationToken cancellationToken = default);

    Task<AuthUserResponse> GetCurrentUserAsync(
        Guid userId,
        CancellationToken cancellationToken = default);

    Task ChangePasswordAsync(
        Guid userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken = default);

    Task ResendConfirmationEmailAsync(
        ResendConfirmationRequest request,
        CancellationToken cancellationToken = default);
}
