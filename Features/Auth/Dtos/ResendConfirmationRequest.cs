using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record ResendConfirmationRequest(
    [Required, EmailAddress] string Email);
