using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record ConfirmEmailRequest(
    [Required] Guid UserId,
    [Required] string Token);
