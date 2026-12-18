using Api.Shared.Domain;

namespace Api.Features.Catalog.Entities;

/// <summary>
/// Warehouse stock unit representing a specific size of a product color variant.
/// </summary>
public sealed class ProductStockItem : AuditableEntity
{
    public Guid ColorVariantId { get; set; }

    public ProductColorVariant ColorVariant { get; set; } = null!;

    public string SizeLabel { get; set; } = string.Empty;

    public int SizeSortOrder { get; set; }

    public string Sku { get; set; } = string.Empty;

    public string? Barcode { get; set; }

    public int QuantityInStock { get; set; }

    public int ReservedQuantity { get; set; }

    public bool IsActive { get; set; } = true;

    public int AvailableQuantity => Math.Max(0, QuantityInStock - ReservedQuantity);

    public bool IsAvailable => IsActive && AvailableQuantity > 0;
}
