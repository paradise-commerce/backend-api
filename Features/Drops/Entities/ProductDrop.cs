using Api.Features.Catalog.Entities;

namespace Api.Features.Drops.Entities;

/// <summary>
/// Join entity associating products with drops.
/// </summary>
public sealed class ProductDrop
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public Guid DropId { get; set; }

    public Drop Drop { get; set; } = null!;
}
