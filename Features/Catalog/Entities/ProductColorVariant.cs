using Api.Shared.Domain;

namespace Api.Features.Catalog.Entities;

/// <summary>
/// Color variant of a product with gallery images, optional price override, and size stock items.
/// </summary>
public sealed class ProductColorVariant : AuditableEntity
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public string? Code { get; set; }

    public LocalizedText Name { get; set; } = new();

    public string Hex { get; set; } = "#000000";

    public List<string> Images { get; set; } = [];

    public decimal? OverridePriceAmount { get; set; }

    public decimal? OverrideCompareAtPriceAmount { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ProductStockItem> StockItems { get; } = [];
}
