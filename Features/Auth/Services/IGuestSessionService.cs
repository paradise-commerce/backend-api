using Api.Features.Auth.Dtos;
using Api.Shared.Auth;

namespace Api.Features.Auth.Services;

public interface IGuestSessionService : IGuestSessionResolver
{
    Task<GuestSessionResponse> CreateGuestSessionAsync(
        string? deviceInfo,
        CancellationToken cancellationToken = default);

    Task<GuestMergeSummaryResponse> MergeExplicitAsync(
        string guestToken,
        Guid userId,
        CancellationToken cancellationToken = default);

    Task<GuestMergeSummaryResponse?> TryMergeDuringAuthAsync(
        string? guestToken,
        Guid userId,
        CancellationToken cancellationToken = default);
}
