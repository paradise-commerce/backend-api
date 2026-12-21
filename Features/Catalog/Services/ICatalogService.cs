using Api.Features.Catalog.Dtos;

namespace Api.Features.Catalog.Services;

public interface ICatalogService
{
    Task<PagedProductsResponse> GetProductsAsync(
        ProductListQuery query,
        string? requestedCurrency,
        CancellationToken cancellationToken = default);

    Task<ProductDetailsDto> GetProductAsync(
        string idOrSlug,
        string? requestedCurrency,
        CancellationToken cancellationToken = default);

    Task<CatalogPricesResponse> GetPricesAsync(
        ProductPriceQuery query,
        string? requestedCurrency,
        CancellationToken cancellationToken = default);

    Task<ProductPriceItemDto> GetProductPriceAsync(
        string idOrSlug,
        string? requestedCurrency,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<ProductListItemDto>> GetBestSellersAsync(
        int limit,
        string? requestedCurrency,
        CancellationToken cancellationToken = default);
}
