using Api.Features.Currencies.Dtos;
using Api.Shared.Dtos;

namespace Api.Features.Catalog.Dtos;

public sealed record ProductListItemDto(
    Guid Id,
    string Slug,
    LocalizedTextDto Title,
    IReadOnlyDictionary<string, LocalizedTextDto> Attributes,
    MoneyDto Price,
    bool IsFeatured,
    IReadOnlyList<ProductCategorySummaryDto> Categories,
    IReadOnlyList<ProductColorVariantDto> Colors);

public sealed record ProductDetailsDto(
    Guid Id,
    string Slug,
    string? Sku,
    LocalizedTextDto Title,
    LocalizedTextDto? Description,
    IReadOnlyDictionary<string, LocalizedTextDto> Attributes,
    MoneyDto Price,
    bool IsFeatured,
    IReadOnlyList<ProductCategorySummaryDto> Categories,
    IReadOnlyList<ProductColorVariantDto> Colors,
    DateTime CreatedAtUtc);

public sealed record PagedProductsResponse(
    IReadOnlyList<ProductListItemDto> Items,
    int Page,
    int PageSize,
    int TotalCount,
    int TotalPages,
    string Currency);
