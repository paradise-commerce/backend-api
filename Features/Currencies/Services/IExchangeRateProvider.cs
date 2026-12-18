namespace Api.Features.Currencies.Services;

internal sealed record ExternalExchangeRate(
    string CurrencyCode,
    decimal RateToUah,
    DateOnly RateDate,
    string Source);

internal interface IExchangeRateProvider
{
    Task<IReadOnlyList<ExternalExchangeRate>> FetchRatesAsync(CancellationToken cancellationToken = default);
}
