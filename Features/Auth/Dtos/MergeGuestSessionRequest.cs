using System.ComponentModel.DataAnnotations;

namespace Api.Features.Auth.Dtos;

public sealed record MergeGuestSessionRequest(
    [Required, MaxLength(256)] string GuestToken);
