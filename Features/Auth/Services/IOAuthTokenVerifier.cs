using Api.Features.Auth.Entities;

namespace Api.Features.Auth.Services;

public interface IOAuthTokenVerifier
{
    ExternalAuthProvider Provider { get; }

    Task<OAuthUserPayload> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default);
}
