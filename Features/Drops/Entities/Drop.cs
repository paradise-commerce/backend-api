using Api.Shared.Domain;

namespace Api.Features.Drops.Entities;

/// <summary>
/// Seasonal drop or limited collection with an optional hero banner and release date.
/// </summary>
public sealed class Drop : AuditableEntity
{
    public string Slug { get; set; } = string.Empty;

    public LocalizedText Title { get; set; } = new();

    public LocalizedText? Description { get; set; }

    public string? BannerImageUrl { get; set; }

    public DateTime ReleaseDateUtc { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ProductDrop> ProductDrops { get; } = [];
}
