using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MaxLength(128)] string Password,
    [MaxLength(256)] string? GuestToken = null);
