using Api.Features.Catalog.Dtos;
using Api.Features.Catalog.Entities;
using Api.Features.Currencies.Services;
using Api.Shared.Domain;
using Api.Shared.Dtos;
using Api.Shared.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace Api.Features.Catalog.Services;

internal sealed class CatalogService(
    AppDbContext dbContext,
    ICurrencyService currencyService,
    IBestSellersStrategy bestSellersStrategy,
    IMemoryCache memoryCache) : ICatalogService
{
    private const int MaxPageSize = 100;
    private const int MaxBestSellersLimit = 50;
    private static readonly TimeSpan BestSellersCacheDuration = TimeSpan.FromMinutes(20);

    public async Task<PagedProductsResponse> GetProductsAsync(
        ProductListQuery query,
        string? requestedCurrency,
        CancellationToken cancellationToken = default)
    {
        if (query.Page < 1)
        {
            throw new DomainException("Page must be greater than or equal to 1.", StatusCodes.Status400BadRequest, "Invalid query", "invalid_page");
        }

        if (query.MinPrice < 0 || query.MaxPrice < 0)
        {
            throw new DomainException("Price filters cannot be negative.", StatusCodes.Status400BadRequest, "Invalid query", "invalid_price_filter");
        }

        if (query.MinPrice > query.MaxPrice)
        {
            throw new DomainException("MinPrice cannot exceed MaxPrice.", StatusCodes.Status400BadRequest, "Invalid query", "invalid_price_range");
        }

        var pageSize = Math.Clamp(query.PageSize, 1, MaxPageSize);
        var conversion = await currencyService.GetContextAsync(requestedCurrency, cancellationToken);

        var productsQuery = dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive);

        productsQuery = await ApplyCategoryFilterAsync(productsQuery, query.CategoryId, query.CategorySlug, cancellationToken);
        productsQuery = ApplyDropFilter(productsQuery, query.DropId, query.DropSlug);
        productsQuery = ApplySearchFilter(productsQuery, query.Search);
        productsQuery = ApplyVariantAndStockFilters(productsQuery, query.Sizes, query.Colors, query.InStockOnly);

        if (query.MinPrice.HasValue)
        {
            var minBase = conversion.ToBaseAmount(query.MinPrice.Value);
            productsQuery = productsQuery.Where(p =>
                p.Prices.Any(pp => pp.IsActive && pp.Amount >= minBase));
        }

        if (query.MaxPrice.HasValue)
        {
            var maxBase = conversion.ToBaseAmount(query.MaxPrice.Value);
            productsQuery = productsQuery.Where(p =>
                p.Prices.Any(pp => pp.IsActive && pp.Amount <= maxBase));
        }

        var totalCount = await productsQuery.CountAsync(cancellationToken);
        var totalPages = totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize);

        if (totalCount == 0)
        {
            return new PagedProductsResponse([], query.Page, pageSize, 0, 0, conversion.TargetCurrency);
        }

        productsQuery = ApplySorting(productsQuery, query.SortBy);

        var products = await productsQuery
            .Skip((query.Page - 1) * pageSize)
            .Take(pageSize)
            .Include(p => p.Prices.Where(pp => pp.IsActive))
            .Include(p => p.ProductCategories)
                .ThenInclude(pc => pc.Category)
            .Include(p => p.ColorVariants.Where(cv => cv.IsActive).OrderBy(cv => cv.SortOrder))
                .ThenInclude(cv => cv.StockItems.Where(si => si.IsActive).OrderBy(si => si.SizeSortOrder))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var items = products.Select(p => MapToListItem(p, conversion)).ToList();

        return new PagedProductsResponse(items, query.Page, pageSize, totalCount, totalPages, conversion.TargetCurrency);
    }

    public async Task<ProductDetailsDto> GetProductAsync(
        string idOrSlug,
        string? requestedCurrency,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idOrSlug))
        {
            throw new DomainException("Product identifier is required.", StatusCodes.Status400BadRequest, "Invalid identifier", "invalid_product_identifier");
        }

        var conversion = await currencyService.GetContextAsync(requestedCurrency, cancellationToken);
        var trimmed = idOrSlug.Trim();
        var isGuid = Guid.TryParse(trimmed, out var productId);
        var normalizedSlug = trimmed.ToLowerInvariant();

        var product = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && (isGuid ? p.Id == productId : p.Slug == normalizedSlug))
            .Include(p => p.Prices.Where(pp => pp.IsActive))
            .Include(p => p.ProductCategories)
                .ThenInclude(pc => pc.Category)
            .Include(p => p.ColorVariants.Where(cv => cv.IsActive).OrderBy(cv => cv.SortOrder))
                .ThenInclude(cv => cv.StockItems.Where(si => si.IsActive).OrderBy(si => si.SizeSortOrder))
            .AsSplitQuery()
            .FirstOrDefaultAsync(cancellationToken);

        if (product is null)
        {
            throw new NotFoundException($"Product '{trimmed}' was not found.", "product_not_found");
        }

        return MapToDetails(product, conversion);
    }

    public async Task<CatalogPricesResponse> GetPricesAsync(
        ProductPriceQuery query,
        string? requestedCurrency,
        CancellationToken cancellationToken = default)
    {
        var conversion = await currencyService.GetContextAsync(requestedCurrency, cancellationToken);

        var productsQuery = dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive);

        if (query.ProductIds is { Length: > 0 })
        {
            var ids = query.ProductIds.Distinct().ToArray();
            productsQuery = productsQuery.Where(p => ids.Contains(p.Id));
        }

        productsQuery = await ApplyCategoryFilterAsync(productsQuery, query.CategoryId, query.CategorySlug, cancellationToken);
        productsQuery = ApplyDropFilter(productsQuery, query.DropId, query.DropSlug);

        var priceRows = await productsQuery
            .OrderByDescending(p => p.CreatedAtUtc)
            .ThenBy(p => p.Id)
            .Select(p => new
            {
                p.Id,
                ActivePrice = p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId == null)
                    .Select(pp => new { pp.Amount, pp.CompareAtAmount })
                    .FirstOrDefault(),
                ColorOverrides = p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId != null)
                    .OrderBy(pp => pp.ColorVariant!.SortOrder)
                    .Select(pp => new
                    {
                        ColorId = pp.ColorVariantId!.Value,
                        pp.Amount,
                        pp.CompareAtAmount
                    })
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var items = priceRows
            .Where(row => row.ActivePrice is not null)
            .Select(row => new ProductPriceItemDto(
                row.Id,
                conversion.Convert(row.ActivePrice!.Amount, row.ActivePrice.CompareAtAmount),
                row.ColorOverrides
                    .Select(co => new ColorPriceOverrideDto(
                        co.ColorId,
                        conversion.Convert(co.Amount, co.CompareAtAmount)))
                    .ToList()))
            .ToList();

        return new CatalogPricesResponse(conversion.TargetCurrency, conversion.BaseCurrency, items);
    }

    public async Task<ProductPriceItemDto> GetProductPriceAsync(
        string idOrSlug,
        string? requestedCurrency,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idOrSlug))
        {
            throw new DomainException("Product identifier is required.", StatusCodes.Status400BadRequest, "Invalid identifier", "invalid_product_identifier");
        }

        var conversion = await currencyService.GetContextAsync(requestedCurrency, cancellationToken);
        var trimmed = idOrSlug.Trim();
        var isGuid = Guid.TryParse(trimmed, out var productId);
        var normalizedSlug = trimmed.ToLowerInvariant();

        var priceRow = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && (isGuid ? p.Id == productId : p.Slug == normalizedSlug))
            .Select(p => new
            {
                p.Id,
                ActivePrice = p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId == null)
                    .Select(pp => new { pp.Amount, pp.CompareAtAmount })
                    .FirstOrDefault(),
                ColorOverrides = p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId != null)
                    .OrderBy(pp => pp.ColorVariant!.SortOrder)
                    .Select(pp => new
                    {
                        ColorId = pp.ColorVariantId!.Value,
                        pp.Amount,
                        pp.CompareAtAmount
                    })
                    .ToList()
            })
            .FirstOrDefaultAsync(cancellationToken);

        if (priceRow is null)
        {
            throw new NotFoundException($"Product '{trimmed}' was not found.", "product_not_found");
        }

        var baseAmount = priceRow.ActivePrice?.Amount ?? 0m;
        var baseCompareAt = priceRow.ActivePrice?.CompareAtAmount;

        return new ProductPriceItemDto(
            priceRow.Id,
            conversion.Convert(baseAmount, baseCompareAt),
            priceRow.ColorOverrides
                .Select(co => new ColorPriceOverrideDto(
                    co.ColorId,
                    conversion.Convert(co.Amount, co.CompareAtAmount)))
                .ToList());
    }

    public async Task<IReadOnlyList<ProductListItemDto>> GetBestSellersAsync(
        int limit,
        string? requestedCurrency,
        CancellationToken cancellationToken = default)
    {
        var clampedLimit = Math.Clamp(limit, 1, MaxBestSellersLimit);
        var conversion = await currencyService.GetContextAsync(requestedCurrency, cancellationToken);
        var cacheKey = $"catalog:best-sellers:{clampedLimit}";

        var productIds = await memoryCache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = BestSellersCacheDuration;
            return await bestSellersStrategy.GetBestSellerProductIdsAsync(clampedLimit, cancellationToken);
        }) ?? [];

        if (productIds.Count == 0)
        {
            return [];
        }

        var products = await dbContext.Products
            .AsNoTracking()
            .Where(p => p.IsActive && productIds.Contains(p.Id))
            .Include(p => p.Prices.Where(pp => pp.IsActive))
            .Include(p => p.ProductCategories)
                .ThenInclude(pc => pc.Category)
            .Include(p => p.ColorVariants.Where(cv => cv.IsActive).OrderBy(cv => cv.SortOrder))
                .ThenInclude(cv => cv.StockItems.Where(si => si.IsActive).OrderBy(si => si.SizeSortOrder))
            .AsSplitQuery()
            .ToListAsync(cancellationToken);

        var productsById = products.ToDictionary(p => p.Id);

        return productIds
            .Where(productsById.ContainsKey)
            .Select(id => MapToListItem(productsById[id], conversion))
            .ToList();
    }

    private static IQueryable<Product> ApplyDropFilter(
        IQueryable<Product> productsQuery,
        Guid? dropId,
        string? dropSlug)
    {
        if (!dropId.HasValue && string.IsNullOrWhiteSpace(dropSlug))
        {
            return productsQuery;
        }

        var normalizedSlug = dropSlug?.Trim().ToLowerInvariant();

        return productsQuery.Where(p => p.ProductDrops.Any(pd =>
            pd.Drop.IsActive &&
            (!dropId.HasValue || pd.DropId == dropId.Value) &&
            (normalizedSlug == null || pd.Drop.Slug == normalizedSlug)));
    }

    private async Task<IQueryable<Product>> ApplyCategoryFilterAsync(
        IQueryable<Product> productsQuery,
        Guid? categoryId,
        string? categorySlug,
        CancellationToken cancellationToken)
    {
        if (!categoryId.HasValue && string.IsNullOrWhiteSpace(categorySlug))
        {
            return productsQuery;
        }

        var normalizedSlug = categorySlug?.Trim().ToLowerInvariant();

        var rootCategoryIds = await dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive &&
                        (!categoryId.HasValue || c.Id == categoryId.Value) &&
                        (normalizedSlug == null || c.Slug == normalizedSlug))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        if (rootCategoryIds.Count == 0)
        {
            return productsQuery.Where(_ => false);
        }

        var childCategoryIds = await dbContext.Categories
            .AsNoTracking()
            .Where(c => c.IsActive && c.ParentId.HasValue && rootCategoryIds.Contains(c.ParentId.Value))
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        var targetIds = rootCategoryIds.Concat(childCategoryIds).Distinct().ToList();

        return productsQuery.Where(p => p.ProductCategories.Any(pc => targetIds.Contains(pc.CategoryId)));
    }

    private static IQueryable<Product> ApplySearchFilter(IQueryable<Product> productsQuery, string? search)
    {
        if (string.IsNullOrWhiteSpace(search))
        {
            return productsQuery;
        }

        var pattern = $"%{search.Trim()}%";

        return productsQuery.Where(p =>
            EF.Functions.ILike(p.Title.En, pattern) ||
            EF.Functions.ILike(p.Title.Uk, pattern) ||
            (p.Description != null && (EF.Functions.ILike(p.Description.En, pattern) || EF.Functions.ILike(p.Description.Uk, pattern))) ||
            (p.Sku != null && EF.Functions.ILike(p.Sku, pattern)) ||
            p.ColorVariants.Any(cv => cv.IsActive && (
                EF.Functions.ILike(cv.Name.En, pattern) ||
                EF.Functions.ILike(cv.Name.Uk, pattern))));
    }

    private static IQueryable<Product> ApplyVariantAndStockFilters(
        IQueryable<Product> productsQuery,
        string[]? sizes,
        string[]? colors,
        bool? inStockOnly)
    {
        var normalizedSizes = sizes?
            .Where(s => !string.IsNullOrWhiteSpace(s))
            .Select(s => s.Trim().ToUpperInvariant())
            .Distinct()
            .ToArray();

        var normalizedColors = colors?
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var requireInStock = inStockOnly == true;

        if (normalizedSizes is { Length: > 0 })
        {
            productsQuery = productsQuery.Where(p => p.ColorVariants.Any(cv =>
                cv.IsActive &&
                cv.StockItems.Any(si =>
                    si.IsActive &&
                    normalizedSizes.Contains(si.SizeLabel.ToUpper()) &&
                    (!requireInStock || si.QuantityInStock > si.ReservedQuantity))));
        }
        else if (requireInStock)
        {
            productsQuery = productsQuery.Where(p => p.ColorVariants.Any(cv =>
                cv.IsActive &&
                cv.StockItems.Any(si => si.IsActive && si.QuantityInStock > si.ReservedQuantity)));
        }

        if (normalizedColors is { Length: > 0 })
        {
            foreach (var color in normalizedColors)
            {
                var hexOrCode = color.ToUpperInvariant();
                var pattern = $"%{color}%";

                productsQuery = productsQuery.Where(p => p.ColorVariants.Any(cv =>
                    cv.IsActive &&
                    (cv.Hex.ToUpper() == hexOrCode ||
                     (cv.Code != null && cv.Code.ToUpper() == hexOrCode) ||
                     EF.Functions.ILike(cv.Name.En, pattern) ||
                     EF.Functions.ILike(cv.Name.Uk, pattern))));
            }
        }

        return productsQuery;
    }

    private static IQueryable<Product> ApplySorting(IQueryable<Product> query, ProductSortBy sortBy) =>
        sortBy switch
        {
            ProductSortBy.Newest => query
                .OrderByDescending(p => p.CreatedAtUtc)
                .ThenBy(p => p.Id),
            ProductSortBy.PriceAsc => query
                .OrderBy(p => p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId == null)
                    .Select(pp => (decimal?)pp.Amount)
                    .FirstOrDefault() ?? 0m)
                .ThenBy(p => p.Id),
            ProductSortBy.PriceDesc => query
                .OrderByDescending(p => p.Prices
                    .Where(pp => pp.IsActive && pp.ColorVariantId == null)
                    .Select(pp => (decimal?)pp.Amount)
                    .FirstOrDefault() ?? 0m)
                .ThenBy(p => p.Id),
            ProductSortBy.TitleAsc => query
                .OrderBy(p => p.Title.Uk)
                .ThenBy(p => p.Title.En)
                .ThenBy(p => p.Id),
            ProductSortBy.TitleDesc => query
                .OrderByDescending(p => p.Title.Uk)
                .ThenByDescending(p => p.Title.En)
                .ThenBy(p => p.Id),
            _ => query
                .OrderByDescending(p => p.CreatedAtUtc)
                .ThenBy(p => p.Id)
        };

    private static ProductListItemDto MapToListItem(Product product, CurrencyContext conversion)
    {
        var activePrice = product.Prices.FirstOrDefault(pp => pp is { IsActive: true, ColorVariantId: null });
        var price = conversion.Convert(activePrice?.Amount ?? 0m, activePrice?.CompareAtAmount);

        return new ProductListItemDto(
            product.Id,
            product.Slug,
            product.Title.ToDto(),
            MapAttributes(product.Attributes),
            price,
            MapCategories(product.ProductCategories),
            MapColors(product.ColorVariants, product.Prices, conversion));
    }

    private static ProductDetailsDto MapToDetails(Product product, CurrencyContext conversion)
    {
        var activePrice = product.Prices.FirstOrDefault(pp => pp is { IsActive: true, ColorVariantId: null });
        var price = conversion.Convert(activePrice?.Amount ?? 0m, activePrice?.CompareAtAmount);

        return new ProductDetailsDto(
            product.Id,
            product.Slug,
            product.Sku,
            product.Title.ToDto(),
            product.Description?.ToDto(),
            MapAttributes(product.Attributes),
            price,
            MapCategories(product.ProductCategories),
            MapColors(product.ColorVariants, product.Prices, conversion),
            product.CreatedAtUtc);
    }

    private static IReadOnlyList<ProductCategorySummaryDto> MapCategories(ICollection<ProductCategory> productCategories) =>
        productCategories
            .Where(pc => pc.Category.IsActive)
            .OrderByDescending(pc => pc.IsPrimary)
            .ThenBy(pc => pc.SortOrder)
            .Select(pc => new ProductCategorySummaryDto(
                pc.CategoryId,
                pc.Category.Slug,
                pc.Category.Name.ToDto(),
                pc.IsPrimary))
            .ToList();

    private static IReadOnlyList<ProductColorVariantDto> MapColors(
        ICollection<ProductColorVariant> colorVariants,
        ICollection<ProductPrice> prices,
        CurrencyContext conversion)
    {
        var overridesByColorId = prices
            .Where(pp => pp is { IsActive: true, ColorVariantId: not null })
            .ToDictionary(pp => pp.ColorVariantId!.Value);

        return colorVariants
            .Where(cv => cv.IsActive)
            .OrderBy(cv => cv.SortOrder)
            .Select(cv => new ProductColorVariantDto(
                cv.Id,
                cv.Code,
                cv.Name.ToDto(),
                cv.Hex,
                cv.Images.ToList(),
                overridesByColorId.TryGetValue(cv.Id, out var colorPrice)
                    ? conversion.Convert(colorPrice.Amount, colorPrice.CompareAtAmount)
                    : null,
                cv.StockItems
                    .Where(si => si.IsActive)
                    .OrderBy(si => si.SizeSortOrder)
                    .ThenBy(si => si.SizeLabel, StringComparer.Ordinal)
                    .Select(si => new ProductSizeDto(
                        si.Id,
                        si.Sku,
                        si.SizeLabel,
                        si.IsAvailable,
                        si.AvailableQuantity))
                    .ToList()))
            .ToList();
    }

    private static IReadOnlyDictionary<string, LocalizedTextDto> MapAttributes(
        IReadOnlyDictionary<string, LocalizedText> attributes) =>
        attributes.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value.ToDto());
}
