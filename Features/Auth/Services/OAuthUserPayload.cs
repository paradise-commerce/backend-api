using Api.Features.Auth.Entities;

namespace Api.Features.Auth.Services;

public sealed record OAuthUserPayload(
    ExternalAuthProvider Provider,
    string Subject,
    string? Email,
    bool EmailVerified,
    string? FirstName,
    string? LastName);
