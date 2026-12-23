using Api.Features.Catalog.Entities;
using Api.Shared.Domain;

namespace Api.Features.Categories.Entities;

/// <summary>
/// Flat product category (e.g., Hoodies, T-Shirts, Man, Women, Limited).
/// </summary>
public sealed class Category : AuditableEntity
{
    public string Slug { get; set; } = string.Empty;

    public LocalizedText Name { get; set; } = new();

    public LocalizedText? Description { get; set; }

    public string? ImageUrl { get; set; }

    public int SortOrder { get; set; }

    public bool ShowOnHome { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ProductCategory> ProductCategories { get; } = [];
}
