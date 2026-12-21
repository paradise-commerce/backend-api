using Api.Features.Drops.Entities;
using Api.Shared.Domain;

namespace Api.Features.Catalog.Entities;

/// <summary>
/// Catalog product with localized metadata, attributes, category links, color variants, and pricing.
/// </summary>
public sealed class Product : AuditableEntity
{
    public string Slug { get; set; } = string.Empty;

    public string? Sku { get; set; }

    public LocalizedText Title { get; set; } = new();

    public LocalizedText? Description { get; set; }

    public Dictionary<string, LocalizedText> Attributes { get; set; } = [];

    public bool IsActive { get; set; } = true;

    public ICollection<ProductCategory> ProductCategories { get; } = [];

    public ICollection<ProductDrop> ProductDrops { get; } = [];

    public ICollection<ProductColorVariant> ColorVariants { get; } = [];

    public ICollection<ProductPrice> Prices { get; } = [];
}
