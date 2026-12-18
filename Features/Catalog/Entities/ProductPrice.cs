using Api.Shared.Domain;

namespace Api.Features.Catalog.Entities;

/// <summary>
/// Dedicated pricing record for a product stored in the server base currency.
/// Separated so currency-switch requests can re-fetch prices without transferring full product payloads.
/// </summary>
public sealed class ProductPrice : AuditableEntity
{
    public Guid ProductId { get; set; }

    public Product Product { get; set; } = null!;

    public decimal Amount { get; set; }

    public decimal? CompareAtAmount { get; set; }

    public string CurrencyCode { get; set; } = "UAH";

    public bool IsActive { get; set; } = true;

    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;

    public DateTime? EffectiveToUtc { get; set; }
}
