using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Shared.Domain;
using Google.Apis.Auth;
using Microsoft.Extensions.Options;

namespace Api.Features.Auth.Services;

internal sealed class GoogleOAuthTokenVerifier(
    IOptions<OAuthOptions> oauthOptions,
    ILogger<GoogleOAuthTokenVerifier> logger) : IOAuthTokenVerifier
{
    public ExternalAuthProvider Provider => ExternalAuthProvider.Google;

    public async Task<OAuthUserPayload> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var clientIds = oauthOptions.Value.GoogleClientIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToArray();

        if (clientIds.Length == 0)
        {
            throw new BusinessRuleException(
                "Google OAuth client IDs are not configured on the server.",
                "oauth_provider_not_configured");
        }

        try
        {
            var payload = await GoogleJsonWebSignature.ValidateAsync(
                idToken,
                new GoogleJsonWebSignature.ValidationSettings
                {
                    Audience = clientIds
                });

            if (string.IsNullOrWhiteSpace(payload.Subject))
            {
                throw new UnauthorizedException("Google ID token is missing subject claim.", "invalid_oauth_token");
            }

            return new OAuthUserPayload(
                Provider: ExternalAuthProvider.Google,
                Subject: payload.Subject,
                Email: payload.Email,
                EmailVerified: payload.EmailVerified,
                FirstName: payload.GivenName,
                LastName: payload.FamilyName);
        }
        catch (InvalidJwtException ex)
        {
            logger.LogWarning(ex, "Google ID token validation failed.");
            throw new UnauthorizedException("Invalid Google ID token.", "invalid_oauth_token");
        }
    }
}
