using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record ChangePasswordRequest(
    [MaxLength(128)] string? CurrentPassword,
    [Required, MinLength(8), MaxLength(128)] string NewPassword);
