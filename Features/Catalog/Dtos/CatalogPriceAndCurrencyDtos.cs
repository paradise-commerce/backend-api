using Api.Features.Currencies.Dtos;

namespace Api.Features.Catalog.Dtos;

public sealed record ColorPriceOverrideDto(
    Guid ColorId,
    MoneyDto Price);

public sealed record ProductPriceItemDto(
    Guid ProductId,
    MoneyDto Price,
    IReadOnlyList<ColorPriceOverrideDto> ColorOverrides);

public sealed record CatalogPricesResponse(
    string Currency,
    string BaseCurrency,
    IReadOnlyList<ProductPriceItemDto> Items);