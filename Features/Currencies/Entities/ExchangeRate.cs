using Api.Shared.Domain;

namespace Api.Features.Currencies.Entities;

/// <summary>
/// Cached currency exchange rate synced periodically from a public provider (e.g., NBU).
/// RateToBase represents how many BaseCurrency units equal 1 unit of CurrencyCode.
/// </summary>
public sealed class ExchangeRate : AuditableEntity
{
    public string BaseCurrency { get; set; } = "UAH";

    public string CurrencyCode { get; set; } = string.Empty;

    public decimal RateToBase { get; set; }

    public string Source { get; set; } = "NBU";

    public DateOnly RateDate { get; set; }

    public DateTime FetchedAtUtc { get; set; }
}
