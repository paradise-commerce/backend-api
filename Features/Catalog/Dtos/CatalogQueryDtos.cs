using System.Text.Json.Serialization;

namespace Api.Features.Catalog.Dtos;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum ProductSortBy
{
    Featured,
    Newest,
    PriceAsc,
    PriceDesc,
    TitleAsc,
    TitleDesc
}

public sealed record ProductListQuery(
    int Page = 1,
    int PageSize = 20,
    Guid? CategoryId = null,
    string? CategorySlug = null,
    string? Search = null,
    string[]? Sizes = null,
    string[]? Colors = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool? InStockOnly = null,
    bool? IsFeatured = null,
    ProductSortBy SortBy = ProductSortBy.Featured);

public sealed record ProductPriceQuery(
    Guid[]? ProductIds = null,
    Guid? CategoryId = null,
    string? CategorySlug = null);
