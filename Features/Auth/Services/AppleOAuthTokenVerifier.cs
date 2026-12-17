using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Shared.Domain;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace Api.Features.Auth.Services;

internal sealed class AppleOAuthTokenVerifier(
    IOptions<OAuthOptions> oauthOptions,
    ILogger<AppleOAuthTokenVerifier> logger) : IOAuthTokenVerifier
{
    private const string AppleIssuer = "https://appleid.apple.com";
    private const string AppleDiscoveryUrl = "https://appleid.apple.com/.well-known/openid-configuration";

    private readonly IConfigurationManager<OpenIdConnectConfiguration> _configurationManager =
        new ConfigurationManager<OpenIdConnectConfiguration>(
            AppleDiscoveryUrl,
            new OpenIdConnectConfigurationRetriever());

    private readonly JsonWebTokenHandler _tokenHandler = new()
    {
        MapInboundClaims = false
    };

    public ExternalAuthProvider Provider => ExternalAuthProvider.Apple;

    public async Task<OAuthUserPayload> VerifyAsync(
        string idToken,
        CancellationToken cancellationToken = default)
    {
        var clientIds = oauthOptions.Value.AppleClientIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToArray();

        if (clientIds.Length == 0)
        {
            throw new BusinessRuleException(
                "Apple OAuth client IDs are not configured on the server.",
                "oauth_provider_not_configured");
        }

        OpenIdConnectConfiguration oidcConfig;
        try
        {
            oidcConfig = await _configurationManager.GetConfigurationAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to retrieve Apple OpenID Connect signing keys.");
            throw new DomainException(
                "Unable to verify Apple ID token at this time.",
                StatusCodes.Status503ServiceUnavailable,
                "External authentication unavailable",
                "oauth_provider_unavailable");
        }

        var validationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = AppleIssuer,
            ValidateAudience = true,
            ValidAudiences = clientIds,
            ValidateIssuerSigningKey = true,
            IssuerSigningKeys = oidcConfig.SigningKeys,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(2)
        };

        var result = await _tokenHandler.ValidateTokenAsync(idToken, validationParameters);
        if (!result.IsValid)
        {
            logger.LogWarning(result.Exception, "Apple ID token validation failed.");
            throw new UnauthorizedException("Invalid Apple ID token.", "invalid_oauth_token");
        }

        var subject = result.Claims.TryGetValue("sub", out var subObj) ? subObj?.ToString() : null;
        if (string.IsNullOrWhiteSpace(subject))
        {
            throw new UnauthorizedException("Apple ID token is missing subject claim.", "invalid_oauth_token");
        }

        var email = result.Claims.TryGetValue("email", out var emailObj) ? emailObj?.ToString() : null;
        var emailVerified = result.Claims.TryGetValue("email_verified", out var verifiedObj)
            && bool.TryParse(verifiedObj?.ToString(), out var parsedVerified)
            && parsedVerified;

        return new OAuthUserPayload(
            Provider: ExternalAuthProvider.Apple,
            Subject: subject,
            Email: email,
            EmailVerified: emailVerified,
            FirstName: null,
            LastName: null);
    }
}
