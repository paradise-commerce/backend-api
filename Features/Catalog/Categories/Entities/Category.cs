using Api.Features.Catalog.Entities;
using Api.Shared.Domain;

namespace Api.Features.Catalog.Categories.Entities;

/// <summary>
/// Product category or seasonal drop/collection (e.g., NIGHT, STILLINESS, CUSTOM, AFTERGLOW).
/// </summary>
public sealed class Category : AuditableEntity
{
    public string Slug { get; set; } = string.Empty;

    public LocalizedText Name { get; set; } = new();

    public LocalizedText? Description { get; set; }

    public string? ImageUrl { get; set; }

    public Guid? ParentId { get; set; }

    public Category? Parent { get; set; }

    public int SortOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Category> Children { get; } = [];

    public ICollection<ProductCategory> ProductCategories { get; } = [];
}
