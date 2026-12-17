namespace Api.Features.Auth.Dtos;

public sealed record GuestMergeSummaryResponse(
    Guid GuestSessionId,
    bool AlreadyMerged,
    IReadOnlyDictionary<string, int> MergedCounts);
