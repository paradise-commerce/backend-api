using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record OAuthLoginRequest(
    [Required] string IdToken,
    [MaxLength(100)] string? FirstName = null,
    [MaxLength(100)] string? LastName = null,
    [MaxLength(256)] string? GuestToken = null);
