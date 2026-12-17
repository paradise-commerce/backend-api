using Api.Features.Auth.Dtos;
using Api.Features.Auth.Entities;
using Api.Features.Auth.Options;
using Api.Shared.Auth;
using Api.Shared.Domain;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Features.Auth.Services;

internal sealed class GuestSessionService(
    AppDbContext dbContext,
    ITokenService tokenService,
    IEnumerable<IGuestSessionMergeHandler> mergeHandlers,
    IOptions<GuestSessionOptions> guestOptions,
    ILogger<GuestSessionService> logger) : IGuestSessionService
{
    public async Task<GuestSessionResponse> CreateGuestSessionAsync(
        string? deviceInfo,
        CancellationToken cancellationToken = default)
    {
        var rawToken = tokenService.GenerateOpaqueToken();
        var tokenHash = tokenService.HashToken(rawToken);
        var expiresAtUtc = DateTime.UtcNow.AddDays(guestOptions.Value.ExpirationDays);

        var session = new GuestSession
        {
            TokenHash = tokenHash,
            ExpiresAtUtc = expiresAtUtc,
            DeviceInfo = Truncate(deviceInfo, 256)
        };

        dbContext.GuestSessions.Add(session);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new GuestSessionResponse(session.Id, rawToken, session.ExpiresAtUtc);
    }

    public async Task<Guid?> ResolveActiveGuestSessionIdAsync(
        string? guestToken,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(guestToken))
        {
            return null;
        }

        var tokenHash = tokenService.HashToken(guestToken.Trim());
        var utcNow = DateTime.UtcNow;

        return await dbContext.GuestSessions
            .AsNoTracking()
            .Where(gs => gs.TokenHash == tokenHash && gs.MergedIntoUserId == null && gs.ExpiresAtUtc > utcNow)
            .Select(gs => (Guid?)gs.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<GuestMergeSummaryResponse> MergeExplicitAsync(
        string guestToken,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var result = await MergeCoreAsync(guestToken, userId, throwOnInvalid: true, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return result!;
    }

    public async Task<GuestMergeSummaryResponse?> TryMergeDuringAuthAsync(
        string? guestToken,
        Guid userId,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(guestToken))
        {
            return null;
        }

        return await MergeCoreAsync(guestToken, userId, throwOnInvalid: false, cancellationToken);
    }

    private async Task<GuestMergeSummaryResponse?> MergeCoreAsync(
        string guestToken,
        Guid userId,
        bool throwOnInvalid,
        CancellationToken cancellationToken)
    {
        var tokenHash = tokenService.HashToken(guestToken.Trim());
        var session = await dbContext.GuestSessions
            .FirstOrDefaultAsync(gs => gs.TokenHash == tokenHash, cancellationToken);

        if (session is null)
        {
            if (throwOnInvalid)
            {
                throw new NotFoundException("Guest session was not found.", "guest_session_not_found");
            }

            logger.LogWarning("Ignored unknown guest token during auth merge for user {UserId}.", userId);
            return null;
        }

        if (session.MergedIntoUserId.HasValue)
        {
            if (session.MergedIntoUserId.Value == userId)
            {
                return new GuestMergeSummaryResponse(session.Id, AlreadyMerged: true, new Dictionary<string, int>());
            }

            if (throwOnInvalid)
            {
                throw new ConflictException(
                    "Guest session has already been merged into another account.",
                    "guest_session_already_merged");
            }

            logger.LogWarning(
                "Ignored guest session {GuestSessionId} during auth merge for user {UserId}; already merged into {OwnerUserId}.",
                session.Id, userId, session.MergedIntoUserId.Value);
            return null;
        }

        var utcNow = DateTime.UtcNow;
        if (session.IsExpired(utcNow))
        {
            if (throwOnInvalid)
            {
                throw new BusinessRuleException("Guest session has expired.", "guest_session_expired");
            }

            logger.LogWarning("Ignored expired guest session {GuestSessionId} during auth merge.", session.Id);
            return null;
        }

        var mergedCounts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var handler in mergeHandlers)
        {
            var mergedCount = await handler.MergeAsync(session.Id, userId, cancellationToken);
            mergedCounts[handler.FeatureKey] = mergedCount;
        }

        session.MergedIntoUserId = userId;
        session.MergedAtUtc = utcNow;

        return new GuestMergeSummaryResponse(session.Id, AlreadyMerged: false, mergedCounts);
    }

    private static string? Truncate(string? value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();
        return trimmed.Length <= maxLength ? trimmed : trimmed[..maxLength];
    }
}
