using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record RegisterRequest(
    [Required, EmailAddress, MaxLength(320)] string Email,
    [Required, MinLength(8), MaxLength(128)] string Password,
    [MaxLength(100)] string? FirstName = null,
    [MaxLength(100)] string? LastName = null,
    [MaxLength(32)] string? PhoneNumber = null,
    [MaxLength(256)] string? GuestToken = null);
