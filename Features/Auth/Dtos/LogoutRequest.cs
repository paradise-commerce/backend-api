using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record LogoutRequest(
    [MaxLength(256)] string? RefreshToken = null,
    bool RevokeAllSessions = false);
