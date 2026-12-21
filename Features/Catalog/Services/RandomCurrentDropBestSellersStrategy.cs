using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Api.Features.Catalog.Services;

/// <summary>
/// Temporary best-sellers strategy: picks random active products from the current active drop
/// (latest <c>ReleaseDateUtc</c> where <c>IsActive = true</c>), and fills any remaining slots
/// with random active products from the rest of the catalog.
/// </summary>
internal sealed class RandomCurrentDropBestSellersStrategy(
    AppDbContext dbContext) : IBestSellersStrategy
{
    public async Task<IReadOnlyList<Guid>> GetBestSellerProductIdsAsync(
        int limit,
        CancellationToken cancellationToken = default)
    {
        if (limit <= 0)
        {
            return [];
        }

        var selected = new List<Guid>(limit);

        var currentDropId = await dbContext.Drops
            .AsNoTracking()
            .Where(d => d.IsActive)
            .OrderByDescending(d => d.ReleaseDateUtc)
            .Select(d => (Guid?)d.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (currentDropId.HasValue)
        {
            var dropProductIds = await dbContext.Products
                .AsNoTracking()
                .Where(p => p.IsActive && p.ProductDrops.Any(pd => pd.DropId == currentDropId.Value))
                .Select(p => p.Id)
                .ToArrayAsync(cancellationToken);

            Random.Shared.Shuffle(dropProductIds);
            selected.AddRange(dropProductIds.Take(limit));
        }

        var remaining = limit - selected.Count;
        if (remaining > 0)
        {
            var fallbackQuery = dbContext.Products
                .AsNoTracking()
                .Where(p => p.IsActive);

            if (selected.Count > 0)
            {
                fallbackQuery = fallbackQuery.Where(p => !selected.Contains(p.Id));
            }

            var fallbackProductIds = await fallbackQuery
                .Select(p => p.Id)
                .ToArrayAsync(cancellationToken);

            Random.Shared.Shuffle(fallbackProductIds);
            selected.AddRange(fallbackProductIds.Take(remaining));
        }

        return selected;
    }
}
