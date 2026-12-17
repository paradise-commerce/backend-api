using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record RefreshTokenRequest(
    [Required] string RefreshToken);
