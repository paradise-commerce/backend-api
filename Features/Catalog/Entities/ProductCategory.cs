using Api.Features.Catalog.Categories.Entities;

namespace Api.Features.Catalog.Entities;

/// <summary>
/// Join entity associating products with one or more categories or drops.
/// </summary>
public sealed class ProductCategory
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public Guid CategoryId { get; set; }

    public Category Category { get; set; } = null!;

    public bool IsPrimary { get; set; }

    public int SortOrder { get; set; }
}
