using Api.Shared.Dtos;
using Api.Features.Currencies.Dtos;

namespace Api.Features.Catalog.Dtos;

public sealed record ProductCategorySummaryDto(
    Guid Id,
    string Slug,
    LocalizedTextDto Name,
    bool IsPrimary);

public sealed record ProductSizeDto(
    Guid VariantId,
    string Sku,
    string Label,
    bool Available,
    int AvailableQuantity);

public sealed record ProductColorVariantDto(
    Guid ColorId,
    string? Code,
    LocalizedTextDto Name,
    string Hex,
    IReadOnlyList<string> Images,
    MoneyDto? PriceOverride,
    IReadOnlyList<ProductSizeDto> Sizes);
