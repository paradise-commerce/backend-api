using Api.Shared.Dtos;

namespace Api.Features.Drops.Dtos;

public sealed record DropDto(
    Guid Id,
    string Slug,
    LocalizedTextDto Title,
    LocalizedTextDto? Description,
    string? BannerImageUrl,
    DateTime ReleaseDateUtc,
    bool IsActive,
    int ProductCount);
