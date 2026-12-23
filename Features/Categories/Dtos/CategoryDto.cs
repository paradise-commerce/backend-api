using Api.Shared.Dtos;

namespace Api.Features.Categories.Dtos;

public sealed record CategoryDto(
    Guid Id,
    string Slug,
    LocalizedTextDto Name,
    LocalizedTextDto? Description,
    string? ImageUrl,
    int SortOrder,
    bool ShowOnHome);
