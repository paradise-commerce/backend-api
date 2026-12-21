namespace Api.Features.Catalog.Services;

/// <summary>
/// Selects ordered product IDs for the best-sellers endpoint.
/// Swap the DI registration in <see cref="CatalogModule"/> to replace the selection strategy.
/// </summary>
public interface IBestSellersStrategy
{
    Task<IReadOnlyList<Guid>> GetBestSellerProductIdsAsync(
        int limit,
        CancellationToken cancellationToken = default);
}
